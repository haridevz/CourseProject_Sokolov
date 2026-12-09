using System;
using System.Data;
using System.IO;
using System.Runtime.InteropServices;
using CourseProject_Sokolov.Models;
using CourseProject_Sokolov.UI;
using Excel = Microsoft.Office.Interop.Excel;

namespace CourseProject_Sokolov.Services
{
    internal static class ExcelReportService
    {
        private const int HeaderRow = 5;

        public static bool BuildOrdersReport(DataView orders, string filterDescription,
                                             decimal revenue, out string filePath, out string error)
        {
            filePath = null;
            error = null;

            Excel.Application application = null;
            Excel.Workbooks workbooks = null;
            Excel.Workbook workbook = null;
            Excel.Sheets sheets = null;
            Excel.Worksheet sheet = null;

            try
            {
                application = new Excel.Application();
                application.Visible = false;
                application.DisplayAlerts = false;

                workbooks = application.Workbooks;
                workbook = workbooks.Add(Type.Missing);
                sheets = workbook.Worksheets;
                sheet = (Excel.Worksheet)sheets[1];
                sheet.Name = "Заказы";

                WriteTitle(sheet, filterDescription);
                int lastRow = WriteTable(sheet, orders);
                WriteTotals(sheet, lastRow, orders, revenue);
                Decorate(sheet, lastRow);

                filePath = Path.Combine(AppPaths.Documents,
                                        AppPaths.TimestampedName("Отчет_по_заказам", ".xlsx"));
                workbook.SaveAs(filePath, Excel.XlFileFormat.xlOpenXMLWorkbook,
                                Type.Missing, Type.Missing, Type.Missing, Type.Missing,
                                Excel.XlSaveAsAccessMode.xlNoChange, Type.Missing,
                                Type.Missing, Type.Missing, Type.Missing, Type.Missing);
                workbook.Close(false, Type.Missing, Type.Missing);
                application.Quit();
                return true;
            }
            catch (Exception ex)
            {
                error = ex.Message;
                try
                {
                    if (workbook != null) workbook.Close(false, Type.Missing, Type.Missing);
                    if (application != null) application.Quit();
                }
                catch (Exception)
                {
                }
                return false;
            }
            finally
            {
                Release(sheet);
                Release(sheets);
                Release(workbook);
                Release(workbooks);
                Release(application);
            }
        }

        private static void WriteTitle(Excel.Worksheet sheet, string filterDescription)
        {
            SetCell(sheet, 1, 1, "Отчет по заказам магазина «Сувенирная лавка»");
            SetCell(sheet, 2, 1, "Условия отбора: " + filterDescription);
            SetCell(sheet, 3, 1, "Сформирован: " + DateTime.Now.ToString("dd.MM.yyyy HH:mm") +
                                 ", пользователь: " + Session.User.FullName);

            Excel.Range title = (Excel.Range)sheet.Cells[1, 1];
            title.Font.Size = 14;
            title.Font.Bold = true;
            Release(title);
        }

        private static int WriteTable(Excel.Worksheet sheet, DataView orders)
        {
            string[] headers =
            {
                "№ заказа", "ФИО клиента", "Телефон", "Дата приёма", "Дата выполнения",
                "ФИО продавца", "Статус", "Скидка, %", "Стоимость, руб."
            };

            var block = new object[orders.Count + 1, headers.Length];
            for (int c = 0; c < headers.Length; c++)
                block[0, c] = headers[c];

            for (int r = 0; r < orders.Count; r++)
            {
                DataRowView row = orders[r];
                block[r + 1, 0] = Convert.ToInt32(row["order_id"]);
                block[r + 1, 1] = Convert.ToString(row["client_name"]);
                block[r + 1, 2] = PersonalData.FormatPhone(Convert.ToString(row["client_phone"]));
                block[r + 1, 3] = Convert.ToDateTime(row["accepted_at"]).ToString("dd.MM.yyyy");
                block[r + 1, 4] = Convert.ToDateTime(row["completed_at"]).ToString("dd.MM.yyyy");
                block[r + 1, 5] = Convert.ToString(row["seller_name"]);
                block[r + 1, 6] = Convert.ToString(row["status_name"]);
                block[r + 1, 7] = Convert.ToDecimal(row["discount_percent"]);
                block[r + 1, 8] = Convert.ToDecimal(row["total"]);
            }

            Excel.Range start = (Excel.Range)sheet.Cells[HeaderRow, 1];
            Excel.Range end = (Excel.Range)sheet.Cells[HeaderRow + orders.Count, headers.Length];
            Excel.Range target = sheet.Range[start, end];
            target.Value2 = block;

            Release(target);
            Release(end);
            Release(start);

            return HeaderRow + orders.Count;
        }

        private static void WriteTotals(Excel.Worksheet sheet, int lastRow,
                                        DataView orders, decimal revenue)
        {
            int completed = 0;
            int cancelled = 0;
            for (int i = 0; i < orders.Count; i++)
            {
                int status = Convert.ToInt32(orders[i]["status_id"]);
                if (status == StatusId.Completed) completed++;
                else if (status == StatusId.Cancelled) cancelled++;
            }

            int row = lastRow + 2;
            SetCell(sheet, row, 1, "Заказов в отчете:");
            SetCell(sheet, row, 3, orders.Count);
            SetCell(sheet, row + 1, 1, "Из них выполнено:");
            SetCell(sheet, row + 1, 3, completed);
            SetCell(sheet, row + 2, 1, "Из них отменено:");
            SetCell(sheet, row + 2, 3, cancelled);
            SetCell(sheet, row + 3, 1, "Выручка по выполненным, руб.:");
            SetCell(sheet, row + 3, 3, revenue);

            for (int i = 0; i <= 3; i++)
            {
                Excel.Range cell = (Excel.Range)sheet.Cells[row + i, 1];
                cell.Font.Bold = true;
                Release(cell);
            }

            Excel.Range total = (Excel.Range)sheet.Cells[row + 3, 3];
            total.Font.Bold = true;
            total.NumberFormat = "#,##0.00";
            Release(total);
        }

        private static void Decorate(Excel.Worksheet sheet, int lastRow)
        {
            Excel.Range headerStart = (Excel.Range)sheet.Cells[HeaderRow, 1];
            Excel.Range headerEnd = (Excel.Range)sheet.Cells[HeaderRow, 9];
            Excel.Range header = sheet.Range[headerStart, headerEnd];
            header.Font.Bold = true;
            header.Interior.Color = ColorToOle(198, 124, 42);
            header.Font.Color = ColorToOle(255, 255, 255);
            header.HorizontalAlignment = Excel.XlHAlign.xlHAlignCenter;

            Excel.Range tableStart = (Excel.Range)sheet.Cells[HeaderRow, 1];
            Excel.Range tableEnd = (Excel.Range)sheet.Cells[lastRow, 9];
            Excel.Range table = sheet.Range[tableStart, tableEnd];
            table.Borders.LineStyle = Excel.XlLineStyle.xlContinuous;
            table.Borders.Weight = Excel.XlBorderWeight.xlThin;

            Excel.Range money = sheet.Range[(Excel.Range)sheet.Cells[HeaderRow + 1, 9],
                                            (Excel.Range)sheet.Cells[lastRow, 9]];
            money.NumberFormat = "#,##0.00";

            Excel.Range columns = sheet.Range[(Excel.Range)sheet.Cells[HeaderRow, 1],
                                              (Excel.Range)sheet.Cells[lastRow, 9]];
            columns.Columns.AutoFit();

            Release(columns);
            Release(money);
            Release(table);
            Release(tableEnd);
            Release(tableStart);
            Release(header);
            Release(headerEnd);
            Release(headerStart);
        }

        private static void SetCell(Excel.Worksheet sheet, int row, int column, object value)
        {
            Excel.Range cell = (Excel.Range)sheet.Cells[row, column];
            cell.Value2 = value;
            Release(cell);
        }

        private static int ColorToOle(int r, int g, int b)
        {
            return r | (g << 8) | (b << 16);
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
