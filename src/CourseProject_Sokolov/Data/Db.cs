using System;
using System.Data;
using CourseProject_Sokolov.Services;
using MySqlConnector;

namespace CourseProject_Sokolov.Data
{
    internal enum DatabaseAvailability
    {
        Ready,
        NeedsSetup,
        Unavailable
    }

    internal static class Db
    {
        private static string _connectionString;

        public static string ConnectionString
        {
            get
            {
                if (_connectionString == null)
                    _connectionString = ConnectionSettings.BuildConnectionString(ConnectionSettings.Load());
                return _connectionString;
            }
        }

        public static void Reload()
        {
            _connectionString = null;
        }

        public static MySqlConnection Open()
        {
            var connection = new MySqlConnection(ConnectionString);
            connection.Open();
            return connection;
        }

        public static MySqlParameter P(string name, object value)
        {
            return new MySqlParameter(name, value ?? DBNull.Value);
        }

        public static DataTable Query(string sql, params MySqlParameter[] args)
        {
            var table = new DataTable();
            using (var connection = Open())
            using (var command = new MySqlCommand(sql, connection))
            {
                if (args != null) command.Parameters.AddRange(args);
                using (var adapter = new MySqlDataAdapter(command))
                {
                    adapter.Fill(table);
                }
            }
            return table;
        }

        public static int Execute(string sql, params MySqlParameter[] args)
        {
            using (var connection = Open())
            using (var command = new MySqlCommand(sql, connection))
            {
                if (args != null) command.Parameters.AddRange(args);
                return command.ExecuteNonQuery();
            }
        }

        public static object Scalar(string sql, params MySqlParameter[] args)
        {
            using (var connection = Open())
            using (var command = new MySqlCommand(sql, connection))
            {
                if (args != null) command.Parameters.AddRange(args);
                var result = command.ExecuteScalar();
                return result == DBNull.Value ? null : result;
            }
        }

        public static long ScalarLong(string sql, params MySqlParameter[] args)
        {
            var value = Scalar(sql, args);
            return value == null ? 0L : Convert.ToInt64(value);
        }

        public static bool TestConnection(out string error)
        {
            return CheckAvailability(out error) == DatabaseAvailability.Ready;
        }

        public static DatabaseAvailability CheckAvailability(out string error)
        {
            try
            {
                using (var connection = Open())
                using (var command = new MySqlCommand("SELECT 1 FROM users JOIN roles USING (role_id) LIMIT 1;", connection))
                {
                    command.ExecuteScalar();
                }
                error = null;
                return DatabaseAvailability.Ready;
            }
            catch (MySqlException ex) when (ex.ErrorCode == MySqlErrorCode.UnknownDatabase
                                         || ex.ErrorCode == MySqlErrorCode.NoSuchTable)
            {
                error = "База данных отсутствует или ещё не инициализирована.";
                return DatabaseAvailability.NeedsSetup;
            }
            catch (Exception ex)
            {
                error = ex.Message;
                return DatabaseAvailability.Unavailable;
            }
        }
    }
}
