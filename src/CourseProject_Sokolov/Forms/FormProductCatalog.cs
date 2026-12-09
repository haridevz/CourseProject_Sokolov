using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
using CourseProject_Sokolov.Data;
using CourseProject_Sokolov.Services;
using CourseProject_Sokolov.UI;

namespace CourseProject_Sokolov.Forms
{
    internal sealed class FormProductCatalog : Form
    {
        private const int PageSize = 8;
        private readonly DataGridView _cards = new DataGridView { Dock = DockStyle.Fill };
        private readonly Label _pageLabel = new Label { Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleCenter };
        private readonly Button _previous = new Button { Text = "Назад", Dock = DockStyle.Fill };
        private readonly Button _next = new Button { Text = "Далее", Dock = DockStyle.Fill };
        private readonly List<Image> _photos = new List<Image>();
        private readonly Image _placeholder = new Bitmap(Properties.Resources.logo);
        private int _page;

        public FormProductCatalog()
        {
            Text = "Карточки товаров — " + AppTheme.AppName;
            Font = AppTheme.Regular();
            BackColor = AppTheme.Background;
            ClientSize = new Size(920, 680);
            MinimumSize = new Size(660, 440);
            StartPosition = FormStartPosition.CenterParent;

            var layout = new TableLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(18), RowCount = 3 };
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 48));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 46));
            var title = new Label { Text = "Карточки товаров", Dock = DockStyle.Fill, Font = AppTheme.Bold(18),
                                    ForeColor = AppTheme.Text, TextAlign = ContentAlignment.MiddleLeft };
            layout.Controls.Add(title, 0, 0);

            AppTheme.StyleGrid(_cards);
            _cards.RowTemplate.Height = 148;
            _cards.Columns.Add(new DataGridViewImageColumn
            {
                HeaderText = "Фото", Width = 152, ImageLayout = DataGridViewImageCellLayout.Zoom,
                SortMode = DataGridViewColumnSortMode.NotSortable,
                DefaultCellStyle = new DataGridViewCellStyle { Padding = new Padding(12) }
            });
            _cards.Columns.Add(new DataGridViewTextBoxColumn
            {
                HeaderText = "Товар", AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill,
                SortMode = DataGridViewColumnSortMode.NotSortable,
                DefaultCellStyle = new DataGridViewCellStyle { WrapMode = DataGridViewTriState.True, Padding = new Padding(12) }
            });
            _cards.Columns.Add(new DataGridViewTextBoxColumn
            {
                HeaderText = "Скидка", Width = 120, SortMode = DataGridViewColumnSortMode.NotSortable,
                DefaultCellStyle = new DataGridViewCellStyle
                {
                    Alignment = DataGridViewContentAlignment.MiddleCenter, Font = AppTheme.Bold(16),
                    ForeColor = Color.FromArgb(32, 99, 55)
                }
            });
            layout.Controls.Add(_cards, 0, 1);

            var actions = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 5, RowCount = 1 };
            actions.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 110));
            actions.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            actions.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 110));
            actions.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 110));
            actions.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 110));
            var refresh = new Button { Text = "Обновить", Dock = DockStyle.Fill };
            var close = new Button { Text = "В меню", Dock = DockStyle.Fill };
            foreach (Button button in new[] { _previous, _next, refresh, close })
                AppTheme.MakeSecondary(button);
            _previous.Click += (sender, e) => LoadPage(_page - 1);
            _next.Click += (sender, e) => LoadPage(_page + 1);
            refresh.Click += (sender, e) => LoadPage(_page);
            close.Click += (sender, e) => Close();
            actions.Controls.Add(_previous, 0, 0);
            actions.Controls.Add(_pageLabel, 1, 0);
            actions.Controls.Add(_next, 2, 0);
            actions.Controls.Add(refresh, 3, 0);
            actions.Controls.Add(close, 4, 0);
            layout.Controls.Add(actions, 0, 2);
            Controls.Add(layout);
            Load += (sender, e) => LoadPage(0);
        }

        private void LoadPage(int page)
        {
            int total = ProductRepository.CountCatalogProducts();
            int pages = Math.Max(1, (int)Math.Ceiling((double)total / PageSize));
            _page = Math.Max(0, Math.Min(page, pages - 1));
            DataTable products = ProductRepository.GetCatalogPage(_page * PageSize, PageSize);

            _cards.Rows.Clear();
            ReleasePhotos();
            foreach (DataRow item in products.Rows)
            {
                int quantity = Convert.ToInt32(item["quantity"]);
                int discount = DiscountService.StockPercent(quantity);
                string manufacturer = Convert.ToString(item["manufacturer"]);
                string description = Convert.ToString(item["description"]);
                string summary = description.Length > 220 ? description.Substring(0, 217) + "…" : description;
                string details = item["name"] + " · " + item["article"] + "\r\n" +
                    (summary.Length == 0 ? Convert.ToString(item["category"]) : summary) + "\r\n" +
                    "Производитель: " + (manufacturer.Length == 0 ? "не указан" : manufacturer) + "\r\n" +
                    "Цена: " + Convert.ToDecimal(item["price"]).ToString("N2") + " руб.    Остаток: " + quantity + " шт.";
                int row = _cards.Rows.Add(Photo(item["photo"] as byte[]), details, discount == 0 ? "—" : discount + " %");
                _cards.Rows[row].Cells[1].ToolTipText = description;
            }
            _cards.ClearSelection();
            _pageLabel.Text = total == 0 ? "Товаров пока нет" : "Страница " + (_page + 1) + " из " + pages;
            _previous.Enabled = _page > 0;
            _next.Enabled = _page + 1 < pages;
        }

        private Image Photo(byte[] bytes)
        {
            if (bytes == null || bytes.Length == 0) return _placeholder;
            try
            {
                using (var stream = new MemoryStream(bytes, false))
                using (var source = Image.FromStream(stream))
                {
                    var image = new Bitmap(source);
                    _photos.Add(image);
                    return image;
                }
            }
            catch (ArgumentException)
            {
                return _placeholder;
            }
        }

        private void ReleasePhotos()
        {
            foreach (Image image in _photos)
                image.Dispose();
            _photos.Clear();
        }

        protected override void Dispose(bool disposing)
        {
            base.Dispose(disposing);
            if (disposing)
            {
                ReleasePhotos();
                _placeholder.Dispose();
            }
        }
    }
}
