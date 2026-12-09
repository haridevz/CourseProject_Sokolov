using System;
using System.Data;
using CourseProject_Sokolov.Models;

namespace CourseProject_Sokolov.Data
{
    internal static class LookupRepository
    {
        public static DataTable Roles()
        {
            return Db.Query("SELECT role_id, name FROM roles ORDER BY role_id;");
        }

        public static DataTable Statuses()
        {
            return Db.Query("SELECT status_id, name FROM statuses ORDER BY status_id;");
        }

        public static DataTable Categories()
        {
            return Db.Query("SELECT category_id, name FROM categories ORDER BY name;");
        }

        public static DataTable Sellers()
        {
            return Db.Query(
                "SELECT DISTINCT u.user_id, u.full_name " +
                "FROM users u JOIN orders o ON o.seller_id = u.user_id " +
                "ORDER BY u.full_name;");
        }

        public static string[] ExportableTables()
        {
            return new[]
            {
                "roles", "statuses", "categories", "users",
                "clients", "products", "orders", "order_items"
            };
        }

        public static string StatusName(int statusId)
        {
            switch (statusId)
            {
                case StatusId.Accepted: return "Принят";
                case StatusId.Completed: return "Выполнен";
                case StatusId.Cancelled: return "Отменен";
                default: return "—";
            }
        }
    }
}
