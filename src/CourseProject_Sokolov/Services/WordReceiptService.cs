using System;
using System.Data;
using System.Linq;
using CourseProject_Sokolov.Data;
using CourseProject_Sokolov.UI;
using static CourseProject_Sokolov.Services.WordDocument;

namespace CourseProject_Sokolov.Services
{
    internal static class WordReceiptService
    {
        public static bool OpenReceipt(int orderId, out string error)
        {
            string path;
            return BuildReceipt(orderId, out path, out error) && TryOpen(path, out error);
        }

        public static bool BuildReceipt(int orderId, out string filePath, out string error)
        {
            filePath = null;
            error = null;
            try
            {
                DataRow header = OrderRepository.GetHeader(orderId);
                if (header == null)
                {
                    error = "Заказ № " + orderId + " не найден.";
                    return false;
                }

                DataTable items = OrderRepository.GetItems(orderId);
                decimal subtotal = items.Rows.Cast<DataRow>().Sum(item => Convert.ToDecimal(item["line_total"]));
                decimal discount = Convert.ToDecimal(header["discount_percent"]);
                decimal total = Convert.ToDecimal(header["total"]);
                var lines = items.Rows.Cast<DataRow>().Select((item, index) => new[]
                {
                    (index + 1).ToString(), Convert.ToString(item["name"]), Convert.ToString(item["quantity"]),
                    Convert.ToDecimal(item["unit_price"]).ToString("N2"), Convert.ToDecimal(item["line_total"]).ToString("N2")
                });
                var table = Table(new[] { 650, 4040, 900, 1750, 1750 },
                    new[] { "№", "Наименование", "Кол-во", "Цена, руб.", "Сумма, руб." }, lines, 2);
                var document = Create(
                    Paragraph("Магазин сувениров «Сувенирная лавка»", 16, true, "center"),
                    Paragraph("ТОВАРНЫЙ ЧЕК № " + header["order_id"], 14, true, "center"),
                    Paragraph("Дата приёма: " + Convert.ToDateTime(header["accepted_at"]).ToString("dd.MM.yyyy")),
                    Paragraph("Дата выполнения: " + Convert.ToDateTime(header["completed_at"]).ToString("dd.MM.yyyy")),
                    Paragraph("Клиент: " + header["client_name"] + ", тел. " +
                              PersonalData.FormatPhone(Convert.ToString(header["client_phone"]))),
                    Paragraph("Продавец: " + header["seller_name"]),
                    table,
                    Paragraph("Стоимость без скидки: " + subtotal.ToString("N2") + " руб.", alignment: "right"),
                    Paragraph("Скидка: " + discount.ToString("0.#") + " % (" +
                              (subtotal - total).ToString("N2") + " руб.)", alignment: "right"),
                    Paragraph("ИТОГО К ОПЛАТЕ: " + total.ToString("N2") + " руб.", 14, true, "right"),
                    Paragraph("Спасибо за покупку!", 11, true, "center"),
                    Paragraph("Товар надлежащего качества обмену и возврату подлежит " +
                              "в течение 14 дней при сохранении товарного вида.", 9, alignment: "center"));
                filePath = Save(document, "Чек_заказ_" + orderId);
                return true;
            }
            catch (Exception ex)
            {
                error = ex.Message;
                return false;
            }
        }
    }
}
