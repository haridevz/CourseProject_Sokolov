using System;
using System.Collections.Generic;
using System.Data;
using CourseProject_Sokolov.Models;
using MySqlConnector;

namespace CourseProject_Sokolov.Data
{
    internal static class OrderRepository
    {
        public static DataTable GetAll()
        {
            return Db.Query(
                "SELECT o.order_id, o.client_phone, c.full_name AS client_name, " +
                "       o.seller_id, u.full_name AS seller_name, " +
                "       o.accepted_at, o.completed_at, o.discount_percent, o.total, " +
                "       o.status_id, s.name AS status_name, " +
                "       (SELECT COUNT(*) FROM order_items i WHERE i.order_id = o.order_id) AS items_count " +
                "FROM orders o " +
                "JOIN clients c ON c.phone = o.client_phone " +
                "JOIN users u ON u.user_id = o.seller_id " +
                "JOIN statuses s ON s.status_id = o.status_id " +
                "ORDER BY o.order_id DESC;");
        }

        public static DataTable GetItems(int orderId)
        {
            return Db.Query(
                "SELECT i.article, p.name, c.name AS category, i.quantity, i.unit_price, " +
                "       (i.quantity * i.unit_price) AS line_total " +
                "FROM order_items i " +
                "JOIN products p ON p.article = i.article " +
                "JOIN categories c ON c.category_id = p.category_id " +
                "WHERE i.order_id = @id ORDER BY p.name;",
                Db.P("@id", orderId));
        }

        public static DataRow GetHeader(int orderId)
        {
            DataTable table = Db.Query(
                "SELECT o.order_id, o.client_phone, c.full_name AS client_name, " +
                "       u.full_name AS seller_name, o.accepted_at, o.completed_at, " +
                "       o.discount_percent, o.total, o.status_id, s.name AS status_name " +
                "FROM orders o " +
                "JOIN clients c ON c.phone = o.client_phone " +
                "JOIN users u ON u.user_id = o.seller_id " +
                "JOIN statuses s ON s.status_id = o.status_id " +
                "WHERE o.order_id = @id;",
                Db.P("@id", orderId));
            return table.Rows.Count == 0 ? null : table.Rows[0];
        }

        public static int NextOrderId()
        {
            return (int)Db.ScalarLong("SELECT IFNULL(MAX(order_id), 0) + 1 FROM orders;");
        }

        public static int Create(string clientPhone, int sellerId, DateTime acceptedAt,
                                 DateTime completedAt, decimal discountPercent, decimal total,
                                 IList<CartLine> lines, out string error)
        {
            error = null;
            using (var connection = Db.Open())
            using (MySqlTransaction transaction = connection.BeginTransaction())
            {
                try
                {
                    int orderId;
                    using (var command = new MySqlCommand(
                        "INSERT INTO orders (client_phone, seller_id, accepted_at, completed_at, " +
                        "                    discount_percent, total, status_id) " +
                        "VALUES (@phone, @seller, @accepted, @completed, @discount, @total, @status);",
                        connection, transaction))
                    {
                        command.Parameters.AddWithValue("@phone", clientPhone);
                        command.Parameters.AddWithValue("@seller", sellerId);
                        command.Parameters.AddWithValue("@accepted", acceptedAt.Date);
                        command.Parameters.AddWithValue("@completed", completedAt.Date);
                        command.Parameters.AddWithValue("@discount", discountPercent);
                        command.Parameters.AddWithValue("@total", total);
                        command.Parameters.AddWithValue("@status", StatusId.Accepted);
                        command.ExecuteNonQuery();
                        orderId = (int)command.LastInsertedId;
                    }

                    foreach (CartLine line in lines)
                    {
                        using (var command = new MySqlCommand(
                            "INSERT INTO order_items (order_id, article, quantity, unit_price) " +
                            "VALUES (@order, @article, @quantity, @price);", connection, transaction))
                        {
                            command.Parameters.AddWithValue("@order", orderId);
                            command.Parameters.AddWithValue("@article", line.Article);
                            command.Parameters.AddWithValue("@quantity", line.Quantity);
                            command.Parameters.AddWithValue("@price", line.Price);
                            command.ExecuteNonQuery();
                        }

                        if (!ProductRepository.TryDecreaseStock(connection, transaction,
                                                                line.Article, line.Quantity))
                        {
                            transaction.Rollback();
                            error = "Товара «" + line.Name + "» не хватает на складе. " +
                                    "Обновите каталог и повторите оформление.";
                            return 0;
                        }
                    }

                    transaction.Commit();
                    return orderId;
                }
                catch (Exception ex)
                {
                    try { transaction.Rollback(); } catch (Exception) { }
                    error = ex.Message;
                    return 0;
                }
            }
        }

        public static void Complete(int orderId)
        {
            Db.Execute(
                "UPDATE orders SET status_id = @status, completed_at = @today " +
                "WHERE order_id = @id AND status_id = @accepted;",
                Db.P("@status", StatusId.Completed), Db.P("@today", DateTime.Today),
                Db.P("@id", orderId), Db.P("@accepted", StatusId.Accepted));
        }

        public static bool Cancel(int orderId, out string error)
        {
            error = null;
            using (var connection = Db.Open())
            using (MySqlTransaction transaction = connection.BeginTransaction())
            {
                try
                {
                    int changed;
                    using (var command = new MySqlCommand(
                        "UPDATE orders SET status_id = @cancelled " +
                        "WHERE order_id = @id AND status_id = @accepted;", connection, transaction))
                    {
                        command.Parameters.AddWithValue("@cancelled", StatusId.Cancelled);
                        command.Parameters.AddWithValue("@id", orderId);
                        command.Parameters.AddWithValue("@accepted", StatusId.Accepted);
                        changed = command.ExecuteNonQuery();
                    }

                    if (changed == 0)
                    {
                        transaction.Rollback();
                        error = "Отменить можно только заказ в статусе «Принят».";
                        return false;
                    }

                    var items = new List<KeyValuePair<string, int>>();
                    using (var command = new MySqlCommand(
                        "SELECT article, quantity FROM order_items WHERE order_id = @id;",
                        connection, transaction))
                    {
                        command.Parameters.AddWithValue("@id", orderId);
                        using (MySqlDataReader reader = command.ExecuteReader())
                        {
                            while (reader.Read())
                                items.Add(new KeyValuePair<string, int>(
                                    reader.GetString(0), reader.GetInt32(1)));
                        }
                    }

                    foreach (KeyValuePair<string, int> item in items)
                        ProductRepository.IncreaseStock(connection, transaction, item.Key, item.Value);

                    transaction.Commit();
                    return true;
                }
                catch (Exception ex)
                {
                    try { transaction.Rollback(); } catch (Exception) { }
                    error = ex.Message;
                    return false;
                }
            }
        }
    }
}
