using System;
using System.Linq;
using CourseProject_Sokolov.Models;

namespace CourseProject_Sokolov.Services
{
    internal static class StockWriteOffDocument
    {
        public static string Save(StockWriteOff operation)
        {
            var lines = operation.Lines.Select(line => new[]
            {
                line.Article, line.ProductName, line.Reason, line.Quantity.ToString(),
                line.UnitPrice.ToString("N2"), line.Total.ToString("N2")
            });
            var table = WordDocument.Table(new[] { 1050, 2450, 2570, 800, 1300, 1350 },
                new[] { "Артикул", "Товар", "Причина", "Кол-во", "Цена, руб.", "Сумма, руб." }, lines, 3);
            var document = WordDocument.Create(
                WordDocument.Paragraph("Магазин сувениров «Сувенирная лавка»", 16, true, "center"),
                WordDocument.Paragraph("Акт о списании товаров № " + operation.Id, 14, true, "center"),
                WordDocument.Paragraph("Дата и время: " + operation.CreatedAt.ToString("dd.MM.yyyy HH:mm")),
                WordDocument.Paragraph("Оформил: " + operation.OperatorName + " (" + operation.OperatorLogin + ")"),
                table,
                WordDocument.Paragraph("Общая сумма списания: " + operation.Total.ToString("N2") + " руб.",
                    14, true, "right"),
                WordDocument.Paragraph("Подпись ответственного __________________________________"));
            return WordDocument.Save(document, "Акт_списания_" + operation.Id);
        }
    }
}
