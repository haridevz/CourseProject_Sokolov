using System;
using System.Configuration;
using System.Data;
using System.Net;
using CourseProject_Sokolov.Data;
using CourseProject_Sokolov.Models;

namespace CourseProject_Sokolov.Services
{
    internal enum LoginOutcome
    {
        Success,
        WrongCredentials,
        WrongCaptcha,
        Locked
    }

    internal sealed class LoginResult
    {
        public LoginOutcome Outcome { get; set; }
        public UserAccount User { get; set; }

        public bool CaptchaRequired { get; set; }

        public int LockSeconds { get; set; }
        public string Message { get; set; }
    }

    internal sealed class AuthService
    {
        public const int LockSeconds = 10;
        public const int MinLoginLength = 4;
        public const int MaxLoginLength = 32;
        public const int MinPasswordLength = 8;
        public const int MaxPasswordLength = 64;
        public const string InvalidCredentialsMessage =
            "Вы ввели неверный логин или пароль. Пожалуйста, проверьте ещё раз введенные данные";

        public bool CaptchaRequired { get; private set; }

        public void Reset()
        {
            CaptchaRequired = false;
        }

        public LoginResult SignIn(string login, string password,
                                  string captchaInput, string captchaExpected)
        {
            var result = new LoginResult();

            if (CaptchaRequired &&
                !string.Equals(captchaInput ?? string.Empty, captchaExpected ?? string.Empty,
                               StringComparison.OrdinalIgnoreCase))
            {
                CaptchaRequired = false;
                result.Outcome = LoginOutcome.WrongCaptcha;
                result.LockSeconds = LockSeconds;
                result.Message = "Проверочный код введён неверно.\n" +
                                 "Вход заблокирован на " + LockSeconds + " секунд.";
                return result;
            }

            UserAccount user = FindUser(login, password);
            if (user != null)
            {
                CaptchaRequired = false;
                result.Outcome = LoginOutcome.Success;
                result.User = user;
                return result;
            }

            if (CaptchaRequired)
            {
                CaptchaRequired = false;
                result.Outcome = LoginOutcome.WrongCaptcha;
                result.LockSeconds = LockSeconds;
                result.Message = InvalidCredentialsMessage + "\n" +
                                 "Вход заблокирован на " + LockSeconds + " секунд.";
                return result;
            }

            CaptchaRequired = true;
            result.Outcome = LoginOutcome.WrongCredentials;
            result.CaptchaRequired = true;
            result.Message = InvalidCredentialsMessage + "\n" +
                             "При повторной попытке потребуется ввести проверочный код.";
            return result;
        }

        public static DataTable GetLoginOptions()
        {
            const string query = "SELECT full_name, login FROM users ORDER BY full_name, login;";
            DataTable accounts = Db.Query(query);
            if (IsLocalServer())
            {
                bool refreshUsers = accounts.Select(
                    "login LIKE 'demo_%' AND (full_name LIKE 'Администратор %' OR " +
                    "full_name LIKE 'Товаровед %' OR full_name LIKE 'Продавец %')").Length > 0;
                if (StandardDataImport.RefreshLegacyDemoData(refreshUsers))
                    accounts = Db.Query(query);
            }

            UserAccount trainingAdmin = GetTrainingAdmin();
            if (trainingAdmin != null)
            {
                foreach (DataRow row in accounts.Rows)
                    if (string.Equals(Convert.ToString(row["login"]), trainingAdmin.Login, StringComparison.OrdinalIgnoreCase))
                        return accounts;
                DataRow option = accounts.NewRow();
                option["full_name"] = trainingAdmin.FullName;
                option["login"] = trainingAdmin.Login;
                accounts.Rows.InsertAt(option, 0);
            }
            return accounts;
        }

        private static UserAccount GetTrainingAdmin()
        {
            bool enabled;
            if (!bool.TryParse(ConfigurationManager.AppSettings["TrainingAdminEnabled"], out enabled) || !enabled)
                return null;

            if (!IsLocalServer())
                return null;

            string login = ConfigurationManager.AppSettings["TrainingAdminLogin"];
            if (string.IsNullOrWhiteSpace(login))
                return null;
            return new UserAccount
            {
                Login = login,
                FullName = "Иванов Алексей Петрович",
                RoleId = RoleId.Administrator,
                RoleName = "Системный администратор"
            };
        }

        private static bool IsLocalServer()
        {
            string host = ConnectionSettings.Load().Server;
            IPAddress address;
            return string.Equals(host, "localhost", StringComparison.OrdinalIgnoreCase)
                || (IPAddress.TryParse(host, out address) && IPAddress.IsLoopback(address));
        }

        private static UserAccount FindUser(string login, string password)
        {
            if (string.IsNullOrEmpty(login) || string.IsNullOrEmpty(password))
                return null;

            UserAccount trainingAdmin = GetTrainingAdmin();
            if (trainingAdmin != null && string.Equals(login, trainingAdmin.Login, StringComparison.OrdinalIgnoreCase)
                && PasswordHasher.Verify(password, ConfigurationManager.AppSettings["TrainingAdminPasswordHash"]))
                return trainingAdmin;

            DataTable table = Db.Query(
                "SELECT u.user_id, u.full_name, u.role_id, r.name AS role_name, " +
                "       u.login, u.password_hash " +
                "FROM users u JOIN roles r ON r.role_id = u.role_id " +
                "WHERE u.login = @login;",
                Db.P("@login", login));

            if (table.Rows.Count == 0)
                return null;

            DataRow row = table.Rows[0];
            if (!PasswordHasher.Verify(password, Convert.ToString(row["password_hash"])))
                return null;

            return new UserAccount
            {
                UserId = Convert.ToInt32(row["user_id"]),
                FullName = Convert.ToString(row["full_name"]),
                RoleId = Convert.ToInt32(row["role_id"]),
                RoleName = Convert.ToString(row["role_name"]),
                Login = Convert.ToString(row["login"])
            };
        }
    }
}
