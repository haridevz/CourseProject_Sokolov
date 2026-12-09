using System;
using System.Collections.Generic;
using System.Configuration;
using System.IO;
using CourseProject_Sokolov.Data;
using MySqlConnector;

namespace CourseProject_Sokolov.Services
{
    internal sealed class ConnectionSettingsData
    {
        public string Server = "localhost";
        public string Port = "3306";
        public string Database = "souvenir_shop";
        public string User = "souvenir_app";
        public string Password = "";
        public string MySqlBinDir = "";
    }

    internal static class ConnectionSettings
    {
        private static string FilePath
        {
            get { return Path.Combine(AppPaths.Root, "connection.config"); }
        }

        public static bool HasOverride
        {
            get { return File.Exists(FilePath); }
        }

        public static ConnectionSettingsData Load()
        {
            if (File.Exists(FilePath))
                return LoadFromFile();
            return LoadFromAppConfig();
        }

        public static void Save(ConnectionSettingsData data)
        {
            var lines = new[]
            {
                "Server=" + data.Server,
                "Port=" + data.Port,
                "Database=" + data.Database,
                "User=" + data.User,
                "Password=" + data.Password,
                "MySqlBinDir=" + data.MySqlBinDir
            };
            File.WriteAllLines(FilePath, lines);
            Db.Reload();
        }

        public static void ResetToDefault()
        {
            if (File.Exists(FilePath))
                File.Delete(FilePath);
            Db.Reload();
        }

        public static string BuildConnectionString(ConnectionSettingsData data)
        {
            uint port;
            if (!uint.TryParse(data.Port, out port))
                port = 3306;

            var builder = new MySqlConnectionStringBuilder
            {
                Server = data.Server,
                Port = port,
                Database = data.Database,
                UserID = data.User,
                Password = data.Password,
                CharacterSet = "utf8mb4",
                AllowPublicKeyRetrieval = true,
                SslMode = MySqlSslMode.Preferred,
                // .NET Framework 4.7.2 can reject TLS 1.3 when it is offered with TLS 1.2.
                TlsVersion = "TLS 1.2",
                DefaultCommandTimeout = 30
            };
            return builder.ConnectionString;
        }

        private static ConnectionSettingsData LoadFromFile()
        {
            var data = new ConnectionSettingsData();
            var values = new Dictionary<string, string>();
            foreach (string line in File.ReadAllLines(FilePath))
            {
                int i = line.IndexOf('=');
                if (i <= 0) continue;
                string key = line.Substring(0, i).Trim();
                string value = line.Substring(i + 1);
                values[key] = key == "Password" ? value : value.Trim();
            }

            string v;
            if (values.TryGetValue("Server", out v)) data.Server = v;
            if (values.TryGetValue("Port", out v)) data.Port = v;
            if (values.TryGetValue("Database", out v)) data.Database = v;
            if (values.TryGetValue("User", out v)) data.User = v;
            if (values.TryGetValue("Password", out v)) data.Password = v;
            if (values.TryGetValue("MySqlBinDir", out v)) data.MySqlBinDir = v;
            return data;
        }

        private static ConnectionSettingsData LoadFromAppConfig()
        {
            var data = new ConnectionSettingsData();

            var cfg = ConfigurationManager.ConnectionStrings["SouvenirShop"];
            if (cfg != null && !string.IsNullOrEmpty(cfg.ConnectionString))
            {
                var builder = new MySqlConnectionStringBuilder(cfg.ConnectionString);
                data.Server = builder.Server;
                data.Port = builder.Port.ToString();
                data.Database = builder.Database;
                data.User = builder.UserID;
                data.Password = builder.Password;
            }

            data.MySqlBinDir = ConfigurationManager.AppSettings["MySqlBinDir"] ?? "";
            return data;
        }
    }
}
