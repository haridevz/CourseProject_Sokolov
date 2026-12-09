using System;
using System.Configuration;
using System.IO;

namespace CourseProject_Sokolov.Services
{
    internal static class AppPaths
    {
        private static string FolderName
        {
            get
            {
                string configured = ConfigurationManager.AppSettings["WorkFolderName"];
                return string.IsNullOrEmpty(configured) ? "SouvenirShop" : configured;
            }
        }

        public static string Root
        {
            get
            {
                return Ensure(Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
                    FolderName));
            }
        }

        public static string Exports
        {
            get { return Ensure(Path.Combine(Root, "Exports")); }
        }

        public static string Backups
        {
            get { return Ensure(Path.Combine(Root, "Backups")); }
        }

        public static string Documents
        {
            get { return Ensure(Path.Combine(Root, "Documents")); }
        }

        public static string MySqlBinDir
        {
            get
            {
                string configured = ConnectionSettings.Load().MySqlBinDir;
                return string.IsNullOrEmpty(configured)
                    ? @"C:\Program Files\MySQL\MySQL Server 9.6\bin"
                    : configured;
            }
        }

        private static string Ensure(string path)
        {
            if (!Directory.Exists(path))
                Directory.CreateDirectory(path);
            return path;
        }

        public static string TimestampedName(string prefix, string extension)
        {
            return prefix + "_" + DateTime.Now.ToString("yyyy-MM-dd_HHmmss") + extension;
        }
    }
}
