using System;
using System.Data;

namespace CourseProject_Sokolov.Data
{
    internal static class UserRepository
    {
        public static DataTable GetAll()
        {
            return Db.Query(
                "SELECT u.user_id, u.full_name, u.role_id, r.name AS role, u.login, " +
                "       (SELECT COUNT(*) FROM orders o WHERE o.seller_id = u.user_id) AS orders_count " +
                "FROM users u JOIN roles r ON r.role_id = u.role_id " +
                "ORDER BY r.role_id, u.full_name;");
        }

        public static bool LoginExists(string login, int exceptId = 0)
        {
            return Db.ScalarLong(
                "SELECT COUNT(*) FROM users WHERE login = @login AND user_id <> @id;",
                Db.P("@login", login), Db.P("@id", exceptId)) > 0;
        }

        public static bool HasOrders(int userId)
        {
            return Db.ScalarLong("SELECT COUNT(*) FROM orders WHERE seller_id = @id;",
                                 Db.P("@id", userId)) > 0;
        }

        public static void Insert(string fullName, int roleId, string login, string passwordHash)
        {
            Db.Execute(
                "INSERT INTO users (full_name, role_id, login, password_hash) " +
                "VALUES (@name, @role, @login, @hash);",
                Db.P("@name", fullName), Db.P("@role", roleId),
                Db.P("@login", login), Db.P("@hash", passwordHash));
        }

        public static void Update(int userId, string fullName, int roleId,
                                  string login, string passwordHash)
        {
            if (string.IsNullOrEmpty(passwordHash))
            {
                Db.Execute(
                    "UPDATE users SET full_name = @name, role_id = @role, login = @login " +
                    "WHERE user_id = @id;",
                    Db.P("@name", fullName), Db.P("@role", roleId),
                    Db.P("@login", login), Db.P("@id", userId));
                return;
            }

            Db.Execute(
                "UPDATE users SET full_name = @name, role_id = @role, login = @login, " +
                "       password_hash = @hash WHERE user_id = @id;",
                Db.P("@name", fullName), Db.P("@role", roleId), Db.P("@login", login),
                Db.P("@hash", passwordHash), Db.P("@id", userId));
        }

        public static void Delete(int userId)
        {
            Db.Execute("DELETE FROM users WHERE user_id = @id;", Db.P("@id", userId));
        }
    }
}
