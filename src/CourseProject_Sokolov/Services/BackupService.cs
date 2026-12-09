using System;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Threading.Tasks;
using CourseProject_Sokolov.Data;
using MySqlConnector;

namespace CourseProject_Sokolov.Services
{
    internal sealed class BackupResult
    {
        public bool Success { get; set; }
        public string FilePath { get; set; }
        public string Error { get; set; }
    }

    internal static class BackupService
    {
        public static BackupResult Backup(string targetFile = null)
        {
            var result = new BackupResult();
            try
            {
                var settings = new MySqlConnectionStringBuilder(Db.ConnectionString);
                string dump = Path.Combine(AppPaths.MySqlBinDir, "mysqldump.exe");
                if (!File.Exists(dump))
                {
                    result.Error = "Не найден mysqldump.exe по пути:\r\n" + dump +
                                   "\r\nПроверьте параметр MySqlBinDir в файле конфигурации.";
                    return result;
                }

                if (string.IsNullOrEmpty(targetFile))
                    targetFile = Path.Combine(AppPaths.Backups,
                        AppPaths.TimestampedName(settings.Database, ".sql"));

                string arguments = string.Format(
                    "--host={0} --port={1} --user={2} --no-tablespaces " +
                    "--set-gtid-purged=OFF --default-character-set=utf8mb4 " +
                    "--routines --events --hex-blob --add-drop-table --result-file=\"{3}\" {4}",
                    settings.Server, settings.Port, settings.UserID, targetFile, settings.Database);

                string error;
                if (!Run(dump, arguments, settings.Password, out error))
                {
                    result.Error = error;
                    return result;
                }

                if (!File.Exists(targetFile) || new FileInfo(targetFile).Length == 0)
                {
                    result.Error = "Файл резервной копии не создан или пуст.";
                    return result;
                }

                result.Success = true;
                result.FilePath = targetFile;
                return result;
            }
            catch (Exception ex)
            {
                result.Error = ex.Message;
                return result;
            }
        }

        public static BackupResult Restore(string sourceFile)
        {
            var result = new BackupResult();
            try
            {
                if (!File.Exists(sourceFile))
                {
                    result.Error = "Файл дампа не найден: " + sourceFile;
                    return result;
                }

                var settings = new MySqlConnectionStringBuilder(Db.ConnectionString);
                string client = Path.Combine(AppPaths.MySqlBinDir, "mysql.exe");
                if (!File.Exists(client))
                {
                    result.Error = "Не найден mysql.exe по пути:\r\n" + client +
                                   "\r\nПроверьте параметр MySqlBinDir в файле конфигурации.";
                    return result;
                }

                string arguments = string.Format(
                    "--host={0} --port={1} --user={2} --binary-mode --default-character-set=utf8mb4 {3}",
                    settings.Server, settings.Port, settings.UserID, settings.Database);

                string error;
                if (!Run(client, arguments, settings.Password, out error, sourceFile))
                {
                    result.Error = error;
                    return result;
                }

                result.Success = true;
                result.FilePath = sourceFile;
                return result;
            }
            catch (Exception ex)
            {
                result.Error = ex.Message;
                return result;
            }
        }

        public static void RunAutomaticBackup()
        {
            try
            {
                Backup();
                CleanupOldBackups(20);
            }
            catch (Exception)
            {
            }
        }

        private static void CleanupOldBackups(int keep)
        {
            try
            {
                var files = new DirectoryInfo(AppPaths.Backups).GetFiles("*.sql");
                Array.Sort(files, delegate (FileInfo a, FileInfo b)
                {
                    return b.LastWriteTimeUtc.CompareTo(a.LastWriteTimeUtc);
                });
                for (int i = keep; i < files.Length; i++)
                    files[i].Delete();
            }
            catch (Exception)
            {
            }
        }

        private static bool Run(string exePath, string arguments, string password,
                                out string error, string inputFile = null)
        {
            var info = new ProcessStartInfo(exePath, arguments)
            {
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardError = true,
                RedirectStandardInput = inputFile != null,
                StandardErrorEncoding = Encoding.UTF8
            };
            info.EnvironmentVariables["MYSQL_PWD"] = password ?? string.Empty;

            using (var process = Process.Start(info))
            {
                Task<string> stderrRead = process.StandardError.ReadToEndAsync();
                IOException inputError = null;
                if (inputFile != null)
                {
                    try
                    {
                        using (Stream destination = process.StandardInput.BaseStream)
                        using (Stream source = File.OpenRead(inputFile))
                            source.CopyTo(destination);
                    }
                    catch (IOException ex)
                    {
                        inputError = ex;
                    }
                }

                string stderr = stderrRead.GetAwaiter().GetResult();
                process.WaitForExit();

                if (process.ExitCode == 0)
                {
                    error = inputError == null ? null : inputError.Message;
                    return inputError == null;
                }

                error = string.IsNullOrEmpty(stderr)
                    ? "Утилита завершилась с кодом " + process.ExitCode + "."
                    : stderr.Trim();
                return false;
            }
        }
    }
}
