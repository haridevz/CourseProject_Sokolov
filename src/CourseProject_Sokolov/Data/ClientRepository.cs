using System;
using System.Data;

namespace CourseProject_Sokolov.Data
{
    internal static class ClientRepository
    {
        public static DataTable GetAll()
        {
            return Db.Query(
                "SELECT c.phone, c.full_name, COUNT(o.order_id) AS orders_count " +
                "FROM clients c LEFT JOIN orders o ON o.client_phone = c.phone " +
                "GROUP BY c.phone, c.full_name ORDER BY c.full_name;");
        }

        public static bool Exists(string phone)
        {
            return Db.ScalarLong("SELECT COUNT(*) FROM clients WHERE phone = @phone;",
                                 Db.P("@phone", phone)) > 0;
        }

        public static bool HasOrders(string phone)
        {
            return Db.ScalarLong("SELECT COUNT(*) FROM orders WHERE client_phone = @phone;",
                                 Db.P("@phone", phone)) > 0;
        }

        public static string GetName(string phone)
        {
            object value = Db.Scalar("SELECT full_name FROM clients WHERE phone = @phone;",
                                     Db.P("@phone", phone));
            return value == null ? null : Convert.ToString(value);
        }

        public static void Insert(string phone, string fullName)
        {
            Db.Execute("INSERT INTO clients (phone, full_name) VALUES (@phone, @name);",
                       Db.P("@phone", phone), Db.P("@name", fullName));
        }

        public static void Update(string originalPhone, string phone, string fullName)
        {
            Db.Execute("UPDATE clients SET phone = @phone, full_name = @name WHERE phone = @original;",
                       Db.P("@phone", phone), Db.P("@name", fullName),
                       Db.P("@original", originalPhone));
        }

        public static void Delete(string phone)
        {
            Db.Execute("DELETE FROM clients WHERE phone = @phone;", Db.P("@phone", phone));
        }
    }
}
