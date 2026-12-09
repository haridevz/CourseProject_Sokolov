using System;
using System.ComponentModel;
using System.Data;
using System.Diagnostics;
using System.IO;
using System.IO.Packaging;
using System.Xml.Linq;
using CourseProject_Sokolov.Data;
using CourseProject_Sokolov.UI;

namespace CourseProject_Sokolov.Services
{
    internal static class WordReceiptService
    {
        private static readonly XNamespace W =
            "http://schemas.openxmlformats.org/wordprocessingml/2006/main";

        public static bool OpenReceipt(int orderId, out string error)
        {
            string path;
            if (!BuildReceipt(orderId, out path, out error))
                return false;

            try
            {
                using (Process.Start(new ProcessStartInfo(path) { UseShellExecute = true }))
                {
                    return true;
                }
            }
            catch (Win32Exception ex)
            {
                error = "Чек сохранён в файл:\r\n" + path + "\r\n\r\n" +
                        "Не удалось запустить программу для просмотра: " + ex.Message;
                return false;
            }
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
                XDocument receipt = CreateReceipt(header, items);
                string path = Path.Combine(AppPaths.Documents,
                    AppPaths.TimestampedName("Чек_заказ_" + orderId,
                                             "_" + Guid.NewGuid().ToString("N") + ".docx"));
                SaveReceipt(receipt, path);
                filePath = path;
                return true;
            }
            catch (Exception ex)
            {
                error = ex.Message;
                return false;
            }
        }

        private static void SaveReceipt(XDocument receipt, string path)
        {
            string temporaryPath = path + ".tmp";
            var file = new FileStream(temporaryPath, FileMode.CreateNew, FileAccess.ReadWrite);
            try
            {
                using (file)
                using (Package package = Package.Open(file, FileMode.Create, FileAccess.ReadWrite))
                {
                    Uri documentUri = PackUriHelper.CreatePartUri(new Uri("word/document.xml", UriKind.Relative));
                    PackagePart part = package.CreatePart(documentUri,
                        "application/vnd.openxmlformats-officedocument.wordprocessingml.document.main+xml",
                        CompressionOption.Normal);
                    package.CreateRelationship(documentUri, TargetMode.Internal,
                        "http://schemas.openxmlformats.org/officeDocument/2006/relationships/officeDocument");
                    using (Stream content = part.GetStream(FileMode.Create, FileAccess.Write))
                        receipt.Save(content);
                }
                File.Move(temporaryPath, path);
            }
            finally
            {
                File.Delete(temporaryPath);
            }
        }

        private static XDocument CreateReceipt(DataRow header, DataTable items)
        {
            decimal subtotal;
            XElement table = CreateItemsTable(items, out subtotal);
            decimal discount = Convert.ToDecimal(header["discount_percent"]);
            decimal total = Convert.ToDecimal(header["total"]);

            return new XDocument(new XElement(W + "document",
                new XAttribute(XNamespace.Xmlns + "w", W),
                new XElement(W + "body",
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
                              "в течение 14 дней при сохранении товарного вида.", 9, alignment: "center"),
                    new XElement(W + "sectPr",
                        new XElement(W + "pgSz", new XAttribute(W + "w", 11906), new XAttribute(W + "h", 16838)),
                        new XElement(W + "pgMar",
                            new XAttribute(W + "top", 1080), new XAttribute(W + "bottom", 1080),
                            new XAttribute(W + "left", 1080), new XAttribute(W + "right", 1080),
                            new XAttribute(W + "header", 540), new XAttribute(W + "footer", 540),
                            new XAttribute(W + "gutter", 0))))));
        }

        private static XElement CreateItemsTable(DataTable items, out decimal subtotal)
        {
            int[] widths = { 650, 4040, 900, 1750, 1750 };
            var borders = new XElement(W + "tblBorders");
            foreach (string edge in new[] { "top", "left", "bottom", "right", "insideH", "insideV" })
                borders.Add(new XElement(W + edge, new XAttribute(W + "val", "single"),
                                         new XAttribute(W + "sz", 4), new XAttribute(W + "color", "B0B0B0")));

            var grid = new XElement(W + "tblGrid");
            foreach (int width in widths)
                grid.Add(new XElement(W + "gridCol", new XAttribute(W + "w", width)));

            var table = new XElement(W + "tbl",
                new XElement(W + "tblPr", borders,
                    new XElement(W + "tblLayout", new XAttribute(W + "type", "fixed"))),
                grid, TableRow(widths, true, "№", "Наименование", "Кол-во", "Цена, руб.", "Сумма, руб."));

            subtotal = 0m;
            int number = 0;
            foreach (DataRow item in items.Rows)
            {
                decimal lineTotal = Convert.ToDecimal(item["line_total"]);
                subtotal += lineTotal;
                table.Add(TableRow(widths, false, (++number).ToString(), Convert.ToString(item["name"]),
                                   Convert.ToString(item["quantity"]),
                                   Convert.ToDecimal(item["unit_price"]).ToString("N2"),
                                   lineTotal.ToString("N2")));
            }
            return table;
        }

        private static XElement TableRow(int[] widths, bool heading, params string[] cells)
        {
            var properties = new XElement(W + "trPr", new XElement(W + "cantSplit"));
            if (heading) properties.Add(new XElement(W + "tblHeader"));
            var row = new XElement(W + "tr", properties);
            for (int i = 0; i < cells.Length; i++)
            {
                row.Add(new XElement(W + "tc",
                    new XElement(W + "tcPr", new XElement(W + "tcW",
                        new XAttribute(W + "w", widths[i]), new XAttribute(W + "type", "dxa"))),
                    Paragraph(cells[i], 10, heading, i >= 2 ? "right" : "left")));
            }
            return row;
        }

        private static XElement Paragraph(string text, int size = 11, bool bold = false, string alignment = "left")
        {
            return new XElement(W + "p",
                new XElement(W + "pPr",
                    new XElement(W + "spacing", new XAttribute(W + "after", 80)),
                    new XElement(W + "jc", new XAttribute(W + "val", alignment))),
                new XElement(W + "r",
                    new XElement(W + "rPr",
                        new XElement(W + "rFonts", new XAttribute(W + "ascii", "Segoe UI"),
                                     new XAttribute(W + "hAnsi", "Segoe UI")),
                        bold ? new XElement(W + "b") : null,
                        new XElement(W + "sz", new XAttribute(W + "val", size * 2))),
                    new XElement(W + "t", new XAttribute(XNamespace.Xml + "space", "preserve"), text)));
        }
    }
}
