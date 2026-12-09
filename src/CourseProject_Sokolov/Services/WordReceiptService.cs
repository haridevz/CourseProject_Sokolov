using System;
using System.Data;
using System.IO;
using System.Runtime.InteropServices;
using CourseProject_Sokolov.UI;
using Word = Microsoft.Office.Interop.Word;

namespace CourseProject_Sokolov.Services
{
    internal static class WordReceiptService
    {
        public static bool BuildReceipt(int orderId, out string filePath, out string error)
        {
            filePath = null;
            error = null;

            DataRow header = Data.OrderRepository.GetHeader(orderId);
            if (header == null)
            {
                error = "Заказ № " + orderId + " не найден.";
                return false;
            }
            DataTable items = Data.OrderRepository.GetItems(orderId);

            Word.Application application = null;
            Word.Documents documents = null;
            Word.Document document = null;

            try
            {
                application = new Word.Application();
                application.Visible = false;
                application.DisplayAlerts = Word.WdAlertLevel.wdAlertsNone;

                documents = application.Documents;
                object missing = Type.Missing;
                document = documents.Add(ref missing, ref missing, ref missing, ref missing);

                WriteHeader(document, header);
                decimal subtotal = WriteItems(document, items);
                WriteTotals(document, header, subtotal);
                WriteFooter(document);

                filePath = Path.Combine(AppPaths.Documents,
                                        "Чек_заказ_" + orderId + "_" +
                                        DateTime.Now.ToString("yyyy-MM-dd_HHmmss") + ".docx");

                object fileName = filePath;
                object format = Word.WdSaveFormat.wdFormatXMLDocument;
                document.SaveAs2(ref fileName, ref format, ref missing, ref missing, ref missing,
                                 ref missing, ref missing, ref missing, ref missing, ref missing,
                                 ref missing, ref missing, ref missing, ref missing, ref missing,
                                 ref missing);

                object save = false;
                document.Close(ref save, ref missing, ref missing);
                application.Quit(ref save, ref missing, ref missing);
                return true;
            }
            catch (Exception ex)
            {
                error = ex.Message;
                try
                {
                    object save = false;
                    object missing = Type.Missing;
                    if (document != null) document.Close(ref save, ref missing, ref missing);
                    if (application != null) application.Quit(ref save, ref missing, ref missing);
                }
                catch (Exception)
                {
                }
                return false;
            }
            finally
            {
                Release(document);
                Release(documents);
                Release(application);
            }
        }

        private static void WriteHeader(Word.Document document, DataRow header)
        {
            AddLine(document, "Магазин сувениров «Сувенирная лавка»", 16, true, Word.WdParagraphAlignment.wdAlignParagraphCenter);
            AddLine(document, "ТОВАРНЫЙ ЧЕК № " + header["order_id"], 14, true, Word.WdParagraphAlignment.wdAlignParagraphCenter);
            AddLine(document, string.Empty, 11, false, Word.WdParagraphAlignment.wdAlignParagraphLeft);

            AddLine(document, "Дата приёма: " +
                    Convert.ToDateTime(header["accepted_at"]).ToString("dd.MM.yyyy"), 11, false,
                    Word.WdParagraphAlignment.wdAlignParagraphLeft);
            AddLine(document, "Дата выполнения: " +
                    Convert.ToDateTime(header["completed_at"]).ToString("dd.MM.yyyy"), 11, false,
                    Word.WdParagraphAlignment.wdAlignParagraphLeft);
            AddLine(document, "Клиент: " + header["client_name"] + ", тел. " +
                    PersonalData.FormatPhone(Convert.ToString(header["client_phone"])), 11, false,
                    Word.WdParagraphAlignment.wdAlignParagraphLeft);
            AddLine(document, "Продавец: " + header["seller_name"], 11, false,
                    Word.WdParagraphAlignment.wdAlignParagraphLeft);
            AddLine(document, string.Empty, 11, false, Word.WdParagraphAlignment.wdAlignParagraphLeft);
        }

        private static decimal WriteItems(Word.Document document, DataTable items)
        {
            Word.Range content = document.Content;
            int position = content.End - 1;
            Word.Range range = document.Range(position, position);
            Release(content);

            Word.Table table = document.Tables.Add(range, items.Rows.Count + 1, 5,
                                                   Type.Missing, Type.Missing);
            table.Borders.InsideLineStyle = Word.WdLineStyle.wdLineStyleSingle;
            table.Borders.OutsideLineStyle = Word.WdLineStyle.wdLineStyleSingle;

            string[] headers = { "№", "Наименование", "Кол-во", "Цена, руб.", "Сумма, руб." };
            for (int c = 0; c < headers.Length; c++)
            {
                Word.Cell cell = table.Cell(1, c + 1);
                cell.Range.Text = headers[c];
                cell.Range.Bold = 1;
                Release(cell);
            }

            decimal subtotal = 0m;
            for (int r = 0; r < items.Rows.Count; r++)
            {
                DataRow item = items.Rows[r];
                decimal lineTotal = Convert.ToDecimal(item["line_total"]);
                subtotal += lineTotal;

                SetCellText(table, r + 2, 1, (r + 1).ToString());
                SetCellText(table, r + 2, 2, Convert.ToString(item["name"]));
                SetCellText(table, r + 2, 3, Convert.ToString(item["quantity"]));
                SetCellText(table, r + 2, 4, Convert.ToDecimal(item["unit_price"]).ToString("N2"));
                SetCellText(table, r + 2, 5, lineTotal.ToString("N2"));
            }

            Release(table);
            Release(range);
            return subtotal;
        }

        private static void WriteTotals(Word.Document document, DataRow header, decimal subtotal)
        {
            decimal discount = Convert.ToDecimal(header["discount_percent"]);
            decimal total = Convert.ToDecimal(header["total"]);

            AddLine(document, string.Empty, 11, false, Word.WdParagraphAlignment.wdAlignParagraphRight);
            AddLine(document, "Стоимость без скидки: " + subtotal.ToString("N2") + " руб.",
                    11, false, Word.WdParagraphAlignment.wdAlignParagraphRight);
            AddLine(document, "Скидка: " + discount.ToString("0.#") + " % (" +
                    (subtotal - total).ToString("N2") + " руб.)",
                    11, false, Word.WdParagraphAlignment.wdAlignParagraphRight);
            AddLine(document, "ИТОГО К ОПЛАТЕ: " + total.ToString("N2") + " руб.",
                    14, true, Word.WdParagraphAlignment.wdAlignParagraphRight);
        }

        private static void WriteFooter(Word.Document document)
        {
            AddLine(document, string.Empty, 11, false, Word.WdParagraphAlignment.wdAlignParagraphLeft);
            AddLine(document, "Спасибо за покупку!", 11, true,
                    Word.WdParagraphAlignment.wdAlignParagraphCenter);
            AddLine(document, "Товар надлежащего качества обмену и возврату подлежит " +
                    "в течение 14 дней при сохранении товарного вида.", 9, false,
                    Word.WdParagraphAlignment.wdAlignParagraphCenter);
        }

        private static void SetCellText(Word.Table table, int row, int column, string text)
        {
            Word.Cell cell = table.Cell(row, column);
            cell.Range.Text = text;
            Release(cell);
        }

        private static void AddLine(Word.Document document, string text, int size, bool bold,
                                    Word.WdParagraphAlignment alignment)
        {
            Word.Paragraphs paragraphs = document.Paragraphs;
            Word.Paragraph paragraph = paragraphs.Add(Type.Missing);
            Word.Range range = paragraph.Range;
            range.End--;
            range.Text = text;

            Word.Font font = range.Font;
            font.Name = "Segoe UI";
            font.Size = size;
            font.Bold = bold ? 1 : 0;
            paragraph.Alignment = alignment;
            paragraph.SpaceAfter = 4;

            Release(font);
            Release(range);
            Release(paragraph);
            Release(paragraphs);
        }

        private static void Release(object comObject)
        {
            if (comObject == null) return;
            try
            {
                Marshal.ReleaseComObject(comObject);
            }
            catch (Exception)
            {
            }
        }
    }
}
