using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.IO.Packaging;
using System.Xml.Linq;

namespace CourseProject_Sokolov.Services
{
    internal static class WordDocument
    {
        private static readonly XNamespace W =
            "http://schemas.openxmlformats.org/wordprocessingml/2006/main";

        public static string Save(XDocument document, string prefix)
        {
            string path = Path.Combine(AppPaths.Documents,
                AppPaths.TimestampedName(prefix, "_" + Guid.NewGuid().ToString("N") + ".docx"));
            string temporary = path + ".tmp";
            var file = new FileStream(temporary, FileMode.CreateNew, FileAccess.ReadWrite);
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
                        document.Save(content);
                }
                File.Move(temporary, path);
                return path;
            }
            finally
            {
                File.Delete(temporary);
            }
        }

        public static bool TryOpen(string path, out string error)
        {
            try
            {
                using (Process.Start(new ProcessStartInfo(path) { UseShellExecute = true }))
                {
                    error = null;
                    return true;
                }
            }
            catch (Win32Exception ex)
            {
                error = "Документ сохранён в файл:\r\n" + path + "\r\n\r\n" +
                        "Не удалось запустить программу для просмотра: " + ex.Message;
                return false;
            }
        }

        public static XDocument Create(params XElement[] elements)
        {
            return new XDocument(new XElement(W + "document",
                new XAttribute(XNamespace.Xmlns + "w", W),
                new XElement(W + "body", elements,
                    new XElement(W + "sectPr",
                        new XElement(W + "pgSz", new XAttribute(W + "w", 11906), new XAttribute(W + "h", 16838)),
                        new XElement(W + "pgMar",
                            new XAttribute(W + "top", 1080), new XAttribute(W + "bottom", 1080),
                            new XAttribute(W + "left", 1080), new XAttribute(W + "right", 1080),
                            new XAttribute(W + "header", 540), new XAttribute(W + "footer", 540),
                            new XAttribute(W + "gutter", 0))))));
        }

        public static XElement Table(int[] widths, string[] headers, IEnumerable<string[]> lines, int firstNumericColumn)
        {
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
                grid, TableRow(widths, headers, true, firstNumericColumn));
            foreach (string[] line in lines)
                table.Add(TableRow(widths, line, false, firstNumericColumn));
            return table;
        }

        private static XElement TableRow(int[] widths, string[] cells, bool heading, int firstNumericColumn)
        {
            var properties = new XElement(W + "trPr", new XElement(W + "cantSplit"));
            if (heading) properties.Add(new XElement(W + "tblHeader"));
            var row = new XElement(W + "tr", properties);
            for (int i = 0; i < cells.Length; i++)
                row.Add(new XElement(W + "tc",
                    new XElement(W + "tcPr", new XElement(W + "tcW",
                        new XAttribute(W + "w", widths[i]), new XAttribute(W + "type", "dxa"))),
                    Paragraph(cells[i], 10, heading, i >= firstNumericColumn ? "right" : "left")));
            return row;
        }

        public static XElement Paragraph(string text, int size = 11, bool bold = false, string alignment = "left")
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
