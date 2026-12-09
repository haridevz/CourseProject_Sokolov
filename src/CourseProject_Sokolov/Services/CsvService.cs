using System;
using System.Collections.Generic;
using System.Data;
using System.IO;
using System.Text;
using CourseProject_Sokolov.Data;
using MySqlConnector;

namespace CourseProject_Sokolov.Services
{
    internal sealed class CsvResult
    {
        public bool Success { get; set; }
        public string FilePath { get; set; }
        public int RowCount { get; set; }
        public string Error { get; set; }
    }

    internal static class CsvService
    {
        private const char Separator = ';';

        public static CsvResult Export(string tableName, string targetFile = null)
        {
            var result = new CsvResult();
            try
            {
                if (!IsKnownTable(tableName))
                {
                    result.Error = "Неизвестная таблица: " + tableName;
                    return result;
                }

                DataTable table = Db.Query("SELECT * FROM `" + tableName + "`;");
                if (string.IsNullOrEmpty(targetFile))
                    targetFile = Path.Combine(AppPaths.Exports, tableName + ".csv");

                var text = new StringBuilder();
                var columns = new List<string>();
                foreach (DataColumn column in table.Columns)
                {
                    if (column.DataType == typeof(byte[])) continue;
                    columns.Add(column.ColumnName);
                }
                text.AppendLine(string.Join(Separator.ToString(), columns.ToArray()));

                foreach (DataRow row in table.Rows)
                {
                    var cells = new List<string>(columns.Count);
                    foreach (string column in columns)
                        cells.Add(Escape(row[column]));
                    text.AppendLine(string.Join(Separator.ToString(), cells.ToArray()));
                }

                File.WriteAllText(targetFile, text.ToString(), new UTF8Encoding(true));

                result.Success = true;
                result.FilePath = targetFile;
                result.RowCount = table.Rows.Count;
                return result;
            }
            catch (Exception ex)
            {
                result.Error = ex.Message;
                return result;
            }
        }

        public static CsvResult Import(string tableName, string sourceFile)
        {
            var result = new CsvResult();
            try
            {
                if (!IsKnownTable(tableName))
                {
                    result.Error = "Неизвестная таблица: " + tableName;
                    return result;
                }
                if (!File.Exists(sourceFile))
                {
                    result.Error = "Файл не найден: " + sourceFile;
                    return result;
                }

                string[] lines = File.ReadAllLines(sourceFile, Encoding.UTF8);
                if (lines.Length < 2)
                {
                    result.Error = "Файл пуст или содержит только заголовок.";
                    return result;
                }

                string[] columns = SplitLine(lines[0]);
                for (int i = 0; i < columns.Length; i++)
                    columns[i] = columns[i].Trim().Trim('"');

                var placeholders = new string[columns.Length];
                var quoted = new string[columns.Length];
                var updates = new string[columns.Length];
                for (int i = 0; i < columns.Length; i++)
                {
                    placeholders[i] = "@p" + i;
                    quoted[i] = "`" + columns[i] + "`";
                    updates[i] = "`" + columns[i] + "` = VALUES(`" + columns[i] + "`)";
                }

                string sql = "INSERT INTO `" + tableName + "` (" +
                             string.Join(", ", quoted) + ") VALUES (" +
                             string.Join(", ", placeholders) + ") " +
                             "ON DUPLICATE KEY UPDATE " + string.Join(", ", updates) + ";";

                int imported = 0;
                using (var connection = Db.Open())
                using (MySqlTransaction transaction = connection.BeginTransaction())
                {
                    try
                    {
                        using (var command = new MySqlCommand(sql, connection, transaction))
                        {
                            for (int i = 0; i < columns.Length; i++)
                                command.Parameters.Add(new MySqlParameter(placeholders[i], null));

                            for (int line = 1; line < lines.Length; line++)
                            {
                                if (lines[line].Trim().Length == 0) continue;

                                string[] values = SplitLine(lines[line]);
                                if (values.Length != columns.Length)
                                {
                                    transaction.Rollback();
                                    result.Error = "Строка " + (line + 1) + ": ожидалось " +
                                                   columns.Length + " полей, найдено " + values.Length + ".";
                                    return result;
                                }

                                for (int i = 0; i < columns.Length; i++)
                                {
                                    string value = Unescape(values[i]);
                                    command.Parameters[i].Value =
                                        value.Length == 0 ? (object)DBNull.Value : value;
                                }
                                command.ExecuteNonQuery();
                                imported++;
                            }
                        }
                        transaction.Commit();
                    }
                    catch (Exception)
                    {
                        try { transaction.Rollback(); } catch (Exception) { }
                        throw;
                    }
                }

                result.Success = true;
                result.FilePath = sourceFile;
                result.RowCount = imported;
                return result;
            }
            catch (Exception ex)
            {
                result.Error = ex.Message;
                return result;
            }
        }

        private static bool IsKnownTable(string tableName)
        {
            foreach (string known in LookupRepository.ExportableTables())
                if (string.Equals(known, tableName, StringComparison.OrdinalIgnoreCase))
                    return true;
            return false;
        }

        private static string Escape(object value)
        {
            if (value == null || value == DBNull.Value) return string.Empty;

            string text = value is DateTime
                ? ((DateTime)value).ToString("yyyy-MM-dd")
                : Convert.ToString(value, System.Globalization.CultureInfo.InvariantCulture);

            if (text.IndexOf(Separator) >= 0 || text.IndexOf('"') >= 0 ||
                text.IndexOf('\n') >= 0 || text.IndexOf('\r') >= 0)
                return "\"" + text.Replace("\"", "\"\"") + "\"";

            return text;
        }

        private static string Unescape(string value)
        {
            string text = value.Trim();
            if (text.Length >= 2 && text[0] == '"' && text[text.Length - 1] == '"')
                text = text.Substring(1, text.Length - 2).Replace("\"\"", "\"");
            return text;
        }

        private static string[] SplitLine(string line)
        {
            var cells = new List<string>();
            var current = new StringBuilder();
            bool inQuotes = false;

            for (int i = 0; i < line.Length; i++)
            {
                char c = line[i];
                if (c == '"')
                {
                    if (inQuotes && i + 1 < line.Length && line[i + 1] == '"')
                    {
                        current.Append('"');
                        i++;
                        continue;
                    }
                    inQuotes = !inQuotes;
                    current.Append(c);
                    continue;
                }
                if (c == Separator && !inQuotes)
                {
                    cells.Add(current.ToString());
                    current.Length = 0;
                    continue;
                }
                current.Append(c);
            }
            cells.Add(current.ToString());
            return cells.ToArray();
        }
    }
}
