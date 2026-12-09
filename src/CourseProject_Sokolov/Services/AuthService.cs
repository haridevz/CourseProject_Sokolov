using System;
using System.Data;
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
                result.Message = "Неверный логин или пароль.\n" +
                                 "Вход заблокирован на " + LockSeconds + " секунд.";
                return result;
            }

            CaptchaRequired = true;
            result.Outcome = LoginOutcome.WrongCredentials;
            result.CaptchaRequired = true;
            result.Message = "Неверный логин или пароль.\n" +
                             "При повторной попытке потребуется ввести проверочный код.";
            return result;
        }

        private static UserAccount FindUser(string login, string password)
        {
            if (string.IsNullOrEmpty(login) || string.IsNullOrEmpty(password))
                return null;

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
