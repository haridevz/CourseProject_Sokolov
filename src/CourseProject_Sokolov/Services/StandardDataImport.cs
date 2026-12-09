using System;
using System.Data;
using System.IO;
using CourseProject_Sokolov.Data;
using MySqlConnector;

namespace CourseProject_Sokolov.Services
{
    internal static class StandardDataImport
    {
        internal const string AdminLogin = "demo_admin_1";
        private const string SchemaMarker = "-- APPLICATION SCHEMA";
        private const string DataMarker = "-- STANDARD DATA";
        private const string WriteOffSchemaMarker = "-- WRITE-OFF SCHEMA";
        private const string LegacyDemoUsersMarker = "-- LEGACY DEMO USERS";
        private const string LegacyDemoClientsMarker = "-- LEGACY DEMO CLIENTS";
        private static readonly string[] Tables =
        {
            "roles", "statuses", "categories", "users", "products", "clients", "orders", "order_items",
            "stock_write_offs", "stock_write_off_items"
        };
        private static readonly string[] SystemDatabases = { "mysql", "sys", "information_schema", "performance_schema" };

        public static void Import(ConnectionSettingsData settings, string adminPassword)
        {
            string database = settings.Database;
            if (string.IsNullOrWhiteSpace(database)
                || Array.Exists(SystemDatabases, name => string.Equals(name, database, StringComparison.OrdinalIgnoreCase)))
                throw new InvalidOperationException("Укажите отдельную базу данных приложения.");

            bool useCustomPassword = !string.IsNullOrEmpty(adminPassword);
            if (useCustomPassword && (adminPassword.Length < AuthService.MinPasswordLength
                                      || adminPassword.Length > AuthService.MaxPasswordLength))
                throw new ArgumentException("Введите допустимый пароль администратора приложения.", nameof(adminPassword));

            string dump = ReadDump();
            int schema = dump.IndexOf(SchemaMarker, StringComparison.Ordinal);
            int data = dump.IndexOf(DataMarker, StringComparison.Ordinal);
            int legacy = dump.IndexOf(LegacyDemoUsersMarker, StringComparison.Ordinal);
            if (schema < 0 || data <= schema || legacy <= data + DataMarker.Length)
                throw new InvalidOperationException("Не найдены разделы стандартных данных.");

            string schemaSql = dump.Substring(schema + SchemaMarker.Length, data - schema - SchemaMarker.Length);
            int dataStart = data + DataMarker.Length;
            string dataSql = dump.Substring(dataStart, legacy - dataStart);
            var builder = new MySqlConnectionStringBuilder(ConnectionSettings.BuildConnectionString(settings))
            {
                Database = string.Empty
            };

            using (var connection = new MySqlConnection(builder.ConnectionString))
            {
                connection.Open();
                SelectDatabase(connection, database);

                if (CountTransactionalTables(connection) < Tables.Length)
                {
                    using (var createTables = new MySqlCommand(schemaSql, connection))
                        createTables.ExecuteNonQuery();
                    if (CountTransactionalTables(connection) != Tables.Length)
                        throw new InvalidOperationException("Не удалось создать все таблицы приложения.");
                }

                using (var transaction = connection.BeginTransaction(IsolationLevel.RepeatableRead))
                using (var command = new MySqlCommand(string.Empty, connection, transaction))
                {
                    for (int i = Tables.Length - 1; i >= 0; i--)
                    {
                        command.CommandText = "DELETE FROM `" + Tables[i] + "`;";
                        command.ExecuteNonQuery();
                    }

                    command.CommandText = dataSql;
                    command.ExecuteNonQuery();

                    if (useCustomPassword)
                    {
                        command.CommandText = "UPDATE users SET password_hash = @hash WHERE login = @login;";
                        command.Parameters.AddWithValue("@hash", PasswordHasher.Hash(adminPassword));
                        command.Parameters.AddWithValue("@login", AdminLogin);
                        if (command.ExecuteNonQuery() != 1)
                            throw new InvalidOperationException("Не найдена стандартная учётная запись администратора.");
                    }

                    transaction.Commit();
                }
            }
        }

        internal static bool RefreshLegacyDemoData(bool refreshUsers)
        {
            string dump = ReadDump();
            int users = dump.IndexOf(LegacyDemoUsersMarker, StringComparison.Ordinal);
            int clients = dump.IndexOf(LegacyDemoClientsMarker, StringComparison.Ordinal);
            if (users < 0 || clients <= users)
                throw new InvalidOperationException("В сборке отсутствует обновление учебных данных.");

            int userSql = users + LegacyDemoUsersMarker.Length;
            bool usersChanged = refreshUsers && TryRefresh(dump.Substring(userSql, clients - userSql));
            TryRefresh(dump.Substring(clients + LegacyDemoClientsMarker.Length));
            return usersChanged;
        }

        private static bool TryRefresh(string sql)
        {
            try
            {
                return Db.Execute(sql) > 0;
            }
            catch (MySqlException ex) when (ex.ErrorCode == MySqlErrorCode.TableAccessDenied
                                         || ex.ErrorCode == MySqlErrorCode.ColumnAccessDenied
                                         || ex.ErrorCode == MySqlErrorCode.OptionPreventsStatement
                                         || ex.ErrorCode == MySqlErrorCode.NoSuchTable)
            {
                return false;
            }
        }

        internal static string ReadWriteOffSchema()
        {
            string dump = ReadDump();
            int start = dump.IndexOf(WriteOffSchemaMarker, StringComparison.Ordinal);
            int end = dump.IndexOf(DataMarker, StringComparison.Ordinal);
            if (start < 0 || end <= start)
                throw new InvalidOperationException("В сборке отсутствует схема журнала списаний.");
            start += WriteOffSchemaMarker.Length;
            return dump.Substring(start, end - start);
        }

        private static string ReadDump()
        {
            using (Stream stream = typeof(StandardDataImport).Assembly.GetManifestResourceStream("SouvenirShop.StandardData.sql"))
            {
                if (stream == null)
                    throw new InvalidOperationException("Стандартные данные отсутствуют в сборке приложения.");
                using (var reader = new StreamReader(stream))
                    return reader.ReadToEnd();
            }
        }

        private static void SelectDatabase(MySqlConnection connection, string database)
        {
            try
            {
                connection.ChangeDatabase(database);
            }
            catch (MySqlException ex) when (ex.ErrorCode == MySqlErrorCode.UnknownDatabase)
            {
                string identifier = "`" + database.Replace("`", "``") + "`";
                using (var command = new MySqlCommand("CREATE DATABASE IF NOT EXISTS " + identifier +
                    " CHARACTER SET utf8mb4 COLLATE utf8mb4_unicode_ci;", connection))
                    command.ExecuteNonQuery();
                connection.ChangeDatabase(database);
            }
        }

        private static int CountTransactionalTables(MySqlConnection connection)
        {
            int count = 0;
            using (var command = new MySqlCommand(
                "SELECT TABLE_NAME, ENGINE FROM information_schema.TABLES WHERE TABLE_SCHEMA = DATABASE();", connection))
            using (var reader = command.ExecuteReader())
            {
                while (reader.Read())
                {
                    string name = reader.GetString(0);
                    if (Array.IndexOf(Tables, name) < 0)
                        continue;
                    if (reader.IsDBNull(1) || !string.Equals(reader.GetString(1), "InnoDB", StringComparison.OrdinalIgnoreCase))
                        throw new InvalidOperationException("Для безопасной замены таблица «" + name + "» должна использовать InnoDB.");
                    count++;
                }
            }
            return count;
        }
    }
}
