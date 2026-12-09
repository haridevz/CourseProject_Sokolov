using System;
using System.Data;

namespace CourseProject_Sokolov.Data
{
    internal static class CategoryRepository
    {
        public static DataTable GetAll()
        {
            return Db.Query(
                "SELECT c.category_id, c.name, COUNT(p.article) AS products_count " +
                "FROM categories c LEFT JOIN products p ON p.category_id = c.category_id " +
                "GROUP BY c.category_id, c.name ORDER BY c.name;");
        }

        public static bool NameExists(string name, int exceptId = 0)
        {
            return Db.ScalarLong(
                "SELECT COUNT(*) FROM categories WHERE name = @name AND category_id <> @id;",
                Db.P("@name", name), Db.P("@id", exceptId)) > 0;
        }

        public static bool HasProducts(int categoryId)
        {
            return Db.ScalarLong(
                "SELECT COUNT(*) FROM products WHERE category_id = @id;",
                Db.P("@id", categoryId)) > 0;
        }

        public static void Insert(string name)
        {
            Db.Execute("INSERT INTO categories (name) VALUES (@name);", Db.P("@name", name));
        }

        public static void Update(int categoryId, string name)
        {
            Db.Execute("UPDATE categories SET name = @name WHERE category_id = @id;",
                       Db.P("@name", name), Db.P("@id", categoryId));
        }

        public static void Delete(int categoryId)
        {
            Db.Execute("DELETE FROM categories WHERE category_id = @id;", Db.P("@id", categoryId));
        }
    }
}
