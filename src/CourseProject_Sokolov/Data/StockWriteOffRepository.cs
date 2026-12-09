using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using CourseProject_Sokolov.Models;
using CourseProject_Sokolov.Services;
using MySqlConnector;

namespace CourseProject_Sokolov.Data
{
    internal static class StockWriteOffRepository
    {
        public const int MaxReasonLength = 200;

        public static void EnsureSchema()
        {
            if (Db.ScalarLong("SELECT COUNT(*) FROM information_schema.TABLES WHERE TABLE_SCHEMA = DATABASE() " +
                              "AND TABLE_NAME IN ('stock_write_offs', 'stock_write_off_items') AND ENGINE = 'InnoDB';") != 2)
            {
                Db.Execute(StandardDataImport.ReadWriteOffSchema());
                if (Db.ScalarLong("SELECT COUNT(*) FROM information_schema.TABLES WHERE TABLE_SCHEMA = DATABASE() " +
                                  "AND TABLE_NAME IN ('stock_write_offs', 'stock_write_off_items') AND ENGINE = 'InnoDB';") != 2)
                    throw new InvalidOperationException("Таблицы журнала списаний должны использовать InnoDB.");
            }
        }

        public static StockWriteOff Create(IList<StockWriteOffLine> selected)
        {
            if (!Session.IsMerchandiser)
                throw new InvalidOperationException("Списание доступно товароведу.");
            if (selected == null || selected.Count == 0)
                throw new InvalidOperationException("Добавьте хотя бы один товар.");
            var articles = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (StockWriteOffLine line in selected)
            {
                if (line == null || string.IsNullOrWhiteSpace(line.Article) || line.Quantity <= 0 ||
                    string.IsNullOrWhiteSpace(line.Reason) || line.Reason.Trim().Length > MaxReasonLength)
                    throw new InvalidOperationException("Укажите товар, положительное количество и причину списания.");
                if (!articles.Add(line.Article))
                    throw new InvalidOperationException("Добавьте каждый товар один раз.");
            }

            UserAccount user = Session.User;
            var result = new StockWriteOff
            {
                CreatedAt = DateTime.Now, OperatorName = user.FullName, OperatorLogin = user.Login
            };
            using (MySqlConnection connection = Db.Open())
            using (MySqlTransaction transaction = connection.BeginTransaction())
            {
                foreach (StockWriteOffLine line in selected.OrderBy(item => item.Article, StringComparer.OrdinalIgnoreCase))
                {
                    var recorded = new StockWriteOffLine { Article = line.Article, Quantity = line.Quantity, Reason = line.Reason.Trim() };
                    using (var command = new MySqlCommand("SELECT name, price FROM products WHERE article = @article FOR UPDATE;",
                                                          connection, transaction))
                    {
                        command.Parameters.AddWithValue("@article", line.Article);
                        using (var reader = command.ExecuteReader())
                        {
                            if (!reader.Read())
                                throw new InvalidOperationException("Товар «" + line.Article + "» не найден.");
                            recorded.ProductName = reader.GetString(0);
                            recorded.UnitPrice = reader.GetDecimal(1);
                        }
                    }
                    if (!ProductRepository.TryDecreaseStock(connection, transaction, line.Article, line.Quantity))
                        throw new InvalidOperationException("Недостаточно товара «" + recorded.ProductName + "» на складе.");
                    result.Lines.Add(recorded);
                    result.Total += recorded.Total;
                }

                using (var command = new MySqlCommand(
                    "INSERT INTO stock_write_offs (created_at, operator_id, operator_name, operator_login, total) " +
                    "VALUES (@date, @userId, @name, @login, @total);", connection, transaction))
                {
                    command.Parameters.AddWithValue("@date", result.CreatedAt);
                    command.Parameters.AddWithValue("@userId", user.UserId);
                    command.Parameters.AddWithValue("@name", result.OperatorName);
                    command.Parameters.AddWithValue("@login", result.OperatorLogin);
                    command.Parameters.AddWithValue("@total", result.Total);
                    command.ExecuteNonQuery();
                    result.Id = command.LastInsertedId;
                }

                using (var command = new MySqlCommand(
                    "INSERT INTO stock_write_off_items (write_off_id, article, product_name, quantity, reason, unit_price) " +
                    "VALUES (@id, @article, @name, @quantity, @reason, @price);", connection, transaction))
                {
                    command.Parameters.AddWithValue("@id", result.Id);
                    var article = command.Parameters.Add("@article", MySqlDbType.VarChar);
                    var name = command.Parameters.Add("@name", MySqlDbType.VarChar);
                    var quantity = command.Parameters.Add("@quantity", MySqlDbType.Int32);
                    var reason = command.Parameters.Add("@reason", MySqlDbType.VarChar);
                    var price = command.Parameters.Add("@price", MySqlDbType.Decimal);
                    foreach (StockWriteOffLine line in result.Lines)
                    {
                        article.Value = line.Article;
                        name.Value = line.ProductName;
                        quantity.Value = line.Quantity;
                        reason.Value = line.Reason;
                        price.Value = line.UnitPrice;
                        command.ExecuteNonQuery();
                    }
                }
                transaction.Commit();
            }
            return result;
        }

        public static DataTable GetHistory()
        {
            return Db.Query("SELECT write_off_id, created_at, operator_name, total FROM stock_write_offs " +
                            "ORDER BY write_off_id DESC;");
        }

        public static StockWriteOff Get(long id)
        {
            DataTable rows = Db.Query(
                "SELECT w.write_off_id, w.created_at, w.operator_name, w.operator_login, w.total, " +
                "i.article, i.product_name, i.quantity, i.reason, i.unit_price " +
                "FROM stock_write_offs w JOIN stock_write_off_items i USING (write_off_id) " +
                "WHERE w.write_off_id = @id ORDER BY i.article;", Db.P("@id", id));
            if (rows.Rows.Count == 0) return null;

            DataRow header = rows.Rows[0];
            var result = new StockWriteOff
            {
                Id = Convert.ToInt64(header["write_off_id"]),
                CreatedAt = Convert.ToDateTime(header["created_at"]),
                OperatorName = Convert.ToString(header["operator_name"]),
                OperatorLogin = Convert.ToString(header["operator_login"]),
                Total = Convert.ToDecimal(header["total"])
            };
            foreach (DataRow row in rows.Rows)
            {
                result.Lines.Add(new StockWriteOffLine
                {
                    Article = Convert.ToString(row["article"]),
                    ProductName = Convert.ToString(row["product_name"]),
                    Quantity = Convert.ToInt32(row["quantity"]),
                    Reason = Convert.ToString(row["reason"]),
                    UnitPrice = Convert.ToDecimal(row["unit_price"])
                });
            }
            return result;
        }
    }
}
