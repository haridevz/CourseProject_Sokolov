using System;
using System.Data;
using MySqlConnector;

namespace CourseProject_Sokolov.Data
{
    internal static class ProductRepository
    {
        public static int CountCatalogProducts()
        {
            return (int)Db.ScalarLong("SELECT COUNT(*) FROM products;");
        }

        public static DataTable GetCatalogPage(int offset, int pageSize)
        {
            bool hasManufacturer = Db.ScalarLong(
                "SELECT COUNT(*) FROM information_schema.COLUMNS WHERE TABLE_SCHEMA = DATABASE() " +
                "AND TABLE_NAME = 'products' AND COLUMN_NAME = 'manufacturer';") > 0;
            string manufacturer = hasManufacturer ? "p.manufacturer" : "NULL";
            return Db.Query(
                "SELECT p.article, p.name, c.name AS category, p.description, p.photo, p.quantity, p.price, " +
                manufacturer + " AS manufacturer FROM products p JOIN categories c ON c.category_id = p.category_id " +
                "ORDER BY p.article LIMIT @pageSize OFFSET @offset;",
                Db.P("@pageSize", pageSize), Db.P("@offset", offset));
        }

        public static DataTable GetAll()
        {
            return Db.Query(
                "SELECT p.article, p.name, p.category_id, c.name AS category, " +
                "       p.description, p.quantity, p.price, " +
                "       (p.photo IS NOT NULL) AS has_photo " +
                "FROM products p JOIN categories c ON c.category_id = p.category_id " +
                "ORDER BY p.article;");
        }

        public static DataTable GetAvailable()
        {
            return Db.Query(
                "SELECT p.article, p.name, c.name AS category, p.price, p.quantity " +
                "FROM products p JOIN categories c ON c.category_id = p.category_id " +
                "WHERE p.quantity > 0 ORDER BY p.name;");
        }

        public static byte[] GetPhoto(string article)
        {
            object value = Db.Scalar("SELECT photo FROM products WHERE article = @article;",
                                     Db.P("@article", article));
            return value as byte[];
        }

        public static bool Exists(string article)
        {
            return Db.ScalarLong("SELECT COUNT(*) FROM products WHERE article = @article;",
                                 Db.P("@article", article)) > 0;
        }

        public static bool IsOrdered(string article)
        {
            return Db.ScalarLong("SELECT COUNT(*) FROM order_items WHERE article = @article;",
                                 Db.P("@article", article)) > 0;
        }

        public static int GetStock(string article)
        {
            return (int)Db.ScalarLong("SELECT quantity FROM products WHERE article = @article;",
                                      Db.P("@article", article));
        }

        public static void Insert(string article, string name, int categoryId,
                                  string description, int quantity, decimal price, byte[] photo)
        {
            Db.Execute(
                "INSERT INTO products (article, name, category_id, description, photo, quantity, price) " +
                "VALUES (@article, @name, @category, @description, @photo, @quantity, @price);",
                Db.P("@article", article), Db.P("@name", name), Db.P("@category", categoryId),
                Db.P("@description", description), Db.P("@photo", photo),
                Db.P("@quantity", quantity), Db.P("@price", price));
        }

        public static void Update(string article, string name, int categoryId,
                                  string description, int quantity, decimal price)
        {
            Db.Execute(
                "UPDATE products SET name = @name, category_id = @category, " +
                "       description = @description, quantity = @quantity, price = @price " +
                "WHERE article = @article;",
                Db.P("@name", name), Db.P("@category", categoryId),
                Db.P("@description", description), Db.P("@quantity", quantity),
                Db.P("@price", price), Db.P("@article", article));
        }

        public static void SetPhoto(string article, byte[] photo)
        {
            Db.Execute("UPDATE products SET photo = @photo WHERE article = @article;",
                       Db.P("@photo", photo), Db.P("@article", article));
        }

        public static void Delete(string article)
        {
            Db.Execute("DELETE FROM products WHERE article = @article;", Db.P("@article", article));
        }

        internal static bool TryDecreaseStock(MySqlConnection connection, MySqlTransaction transaction,
                                              string article, int count)
        {
            using (var command = new MySqlCommand(
                "UPDATE products SET quantity = quantity - @count " +
                "WHERE article = @article AND quantity >= @count;", connection, transaction))
            {
                command.Parameters.AddWithValue("@count", count);
                command.Parameters.AddWithValue("@article", article);
                return command.ExecuteNonQuery() == 1;
            }
        }

        internal static void IncreaseStock(MySqlConnection connection, MySqlTransaction transaction,
                                           string article, int count)
        {
            using (var command = new MySqlCommand(
                "UPDATE products SET quantity = quantity + @count WHERE article = @article;",
                connection, transaction))
            {
                command.Parameters.AddWithValue("@count", count);
                command.Parameters.AddWithValue("@article", article);
                command.ExecuteNonQuery();
            }
        }
    }
}
