using System;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using CourseProject_Sokolov.Data;
using CourseProject_Sokolov.Models;
using CourseProject_Sokolov.Services;
using CourseProject_Sokolov.UI;

namespace CourseProject_Sokolov.Forms
{
    internal sealed class FormStockWriteOff : Form
    {
        private readonly BindingList<StockWriteOffLine> _lines = new BindingList<StockWriteOffLine>();
        private readonly ComboBox _products = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Dock = DockStyle.Fill };
        private readonly NumericUpDown _quantity = new NumericUpDown { Minimum = 1, Maximum = int.MaxValue, Dock = DockStyle.Fill };
        private readonly TextBox _reason = new TextBox { MaxLength = StockWriteOffRepository.MaxReasonLength, Dock = DockStyle.Fill };
        private readonly DataGridView _draft = new DataGridView { Dock = DockStyle.Fill, AutoGenerateColumns = false };
        private readonly DataGridView _history = new DataGridView { Dock = DockStyle.Fill, AutoGenerateColumns = false };
        private readonly Label _total = new Label { AutoSize = true, Padding = new Padding(6, 8, 0, 0) };
        private readonly Button _submit = new Button { Text = "Списать и открыть акт", AutoSize = true, Enabled = false };

        public FormStockWriteOff()
        {
            Text = "Списание товаров — " + AppTheme.AppName;
            Font = AppTheme.Regular();
            BackColor = AppTheme.Background;
            ClientSize = new Size(1000, 590);
            MinimumSize = new Size(750, 440);
            StartPosition = FormStartPosition.CenterParent;

            var tabs = new TabControl { Dock = DockStyle.Fill };
            tabs.TabPages.Add(BuildDraftTab());
            tabs.TabPages.Add(BuildHistoryTab());
            Controls.Add(tabs);
            Load += LoadWriteOff;
        }

        private TabPage BuildDraftTab()
        {
            var page = new TabPage("Новое списание");
            var layout = new TableLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(14), RowCount = 3 };
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 72));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 46));

            var fields = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 4, RowCount = 2 };
            fields.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 40F));
            fields.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 100));
            fields.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 60F));
            fields.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 112));
            fields.RowStyles.Add(new RowStyle(SizeType.Absolute, 25));
            fields.RowStyles.Add(new RowStyle(SizeType.Absolute, 34));
            fields.Controls.Add(new Label { Text = "Товар", AutoSize = true }, 0, 0);
            fields.Controls.Add(new Label { Text = "Количество", AutoSize = true }, 1, 0);
            fields.Controls.Add(new Label { Text = "Причина списания", AutoSize = true }, 2, 0);
            fields.Controls.Add(_products, 0, 1);
            fields.Controls.Add(_quantity, 1, 1);
            fields.Controls.Add(_reason, 2, 1);
            var add = new Button { Text = "Добавить", Dock = DockStyle.Fill };
            AppTheme.MakeSecondary(add);
            add.Click += AddLine;
            fields.Controls.Add(add, 3, 1);
            _products.SelectedIndexChanged += (sender, e) =>
            {
                var product = _products.SelectedItem as DataRowView;
                _quantity.Maximum = product == null ? 1 : Math.Max(1, Convert.ToInt32(product["quantity"]));
                _quantity.Value = 1;
            };
            layout.Controls.Add(fields, 0, 0);

            AppTheme.StyleGrid(_draft);
            AddColumn(_draft, nameof(StockWriteOffLine.Article), "Артикул", 100);
            AddColumn(_draft, nameof(StockWriteOffLine.ProductName), "Товар", 160, fill: true);
            AddColumn(_draft, nameof(StockWriteOffLine.Quantity), "Кол-во", 78);
            AddColumn(_draft, nameof(StockWriteOffLine.Reason), "Причина", 160, fill: true);
            AddColumn(_draft, nameof(StockWriteOffLine.UnitPrice), "Цена, руб.", 100, "N2");
            AddColumn(_draft, nameof(StockWriteOffLine.Total), "Сумма, руб.", 115, "N2");
            _draft.DataSource = _lines;
            layout.Controls.Add(_draft, 0, 1);

            var remove = new Button { Text = "Убрать позицию", AutoSize = true, Height = 34 };
            AppTheme.MakeSecondary(remove);
            AppTheme.MakePrimary(_submit);
            _submit.Height = 34;
            _submit.Click += Submit;
            remove.Click += (sender, e) =>
            {
                if (_draft.CurrentRow != null && _draft.CurrentRow.DataBoundItem is StockWriteOffLine line)
                    _lines.Remove(line);
            };
            var actions = new FlowLayoutPanel { Dock = DockStyle.Fill };
            actions.Controls.Add(_submit);
            actions.Controls.Add(remove);
            actions.Controls.Add(_total);
            _lines.ListChanged += (sender, e) => UpdateTotal();
            UpdateTotal();
            layout.Controls.Add(actions, 0, 2);
            page.Controls.Add(layout);
            return page;
        }

        private TabPage BuildHistoryTab()
        {
            var page = new TabPage("Журнал списаний");
            var layout = new TableLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(14), RowCount = 2 };
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 46));
            AppTheme.StyleGrid(_history);
            AddColumn(_history, "write_off_id", "№", 90);
            AddColumn(_history, "created_at", "Дата и время", 185, "dd.MM.yyyy HH:mm");
            AddColumn(_history, "operator_name", "Оформил", 230, fill: true);
            AddColumn(_history, "total", "Сумма, руб.", 150, "N2");
            layout.Controls.Add(_history, 0, 0);
            var open = new Button { Text = "Открыть акт", AutoSize = true, Height = 34 };
            var refresh = new Button { Text = "Обновить", AutoSize = true, Height = 34 };
            AppTheme.MakePrimary(open);
            AppTheme.MakeSecondary(refresh);
            open.Click += (sender, e) => OpenSelectedAct();
            refresh.Click += (sender, e) => RefreshHistory();
            var actions = new FlowLayoutPanel { Dock = DockStyle.Fill };
            actions.Controls.Add(open);
            actions.Controls.Add(refresh);
            layout.Controls.Add(actions, 0, 1);
            page.Controls.Add(layout);
            return page;
        }

        private static void AddColumn(DataGridView grid, string property, string title, int width,
                                      string format = null, bool fill = false)
        {
            var column = new DataGridViewTextBoxColumn
            {
                DataPropertyName = property, HeaderText = title, Width = width,
                SortMode = DataGridViewColumnSortMode.NotSortable
            };
            if (fill) column.AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill;
            if (format != null) column.DefaultCellStyle.Format = format;
            grid.Columns.Add(column);
        }

        private void LoadWriteOff(object sender, EventArgs e)
        {
            try
            {
                StockWriteOffRepository.EnsureSchema();
                RefreshProducts();
                RefreshHistory();
            }
            catch (Exception ex)
            {
                Navigation.Error("Не удалось открыть журнал списаний:\r\n" + ex.Message);
                Close();
            }
        }

        private void RefreshProducts()
        {
            DataTable products = ProductRepository.GetAvailable();
            products.Columns.Add("picker_name", typeof(string), "article + ' — ' + name");
            _products.DisplayMember = "picker_name";
            _products.DataSource = products;
            _products.SelectedIndex = -1;
        }

        private void RefreshHistory()
        {
            _history.DataSource = StockWriteOffRepository.GetHistory();
        }

        private void AddLine(object sender, EventArgs e)
        {
            var product = _products.SelectedItem as DataRowView;
            string reason = _reason.Text.Trim();
            if (product == null || reason.Length == 0)
            {
                Navigation.Warn("Выберите товар и укажите причину списания.");
                return;
            }
            string article = Convert.ToString(product["article"]);
            if (_lines.Any(item => string.Equals(item.Article, article, StringComparison.OrdinalIgnoreCase)))
            {
                Navigation.Warn("Этот товар уже добавлен. Уберите позицию, чтобы изменить количество или причину.");
                return;
            }
            _lines.Add(new StockWriteOffLine
            {
                Article = article, ProductName = Convert.ToString(product["name"]),
                Quantity = (int)_quantity.Value, UnitPrice = Convert.ToDecimal(product["price"]), Reason = reason
            });
            _reason.Clear();
        }

        private void UpdateTotal()
        {
            _submit.Enabled = _lines.Count > 0;
            _total.Text = "Итого: " + _lines.Sum(item => item.Total).ToString("N2") + " руб.";
        }

        private void Submit(object sender, EventArgs e)
        {
            if (_lines.Count == 0 || !Navigation.Ask("Списать выбранные товары со склада?") || !Session.IsMerchandiser)
                return;
            StockWriteOff operation;
            try
            {
                operation = StockWriteOffRepository.Create(_lines);
            }
            catch (Exception ex)
            {
                Navigation.Error("Не удалось списать товары:\r\n" + ex.Message);
                return;
            }
            _lines.Clear();
            OpenAct(operation);
            if (!Session.IsSignedIn) return;
            try
            {
                RefreshProducts();
                RefreshHistory();
            }
            catch (Exception ex)
            {
                Navigation.Warn("Списание сохранено. Не удалось обновить список:\r\n" + ex.Message);
            }
        }

        private void OpenSelectedAct()
        {
            var row = _history.CurrentRow == null ? null : _history.CurrentRow.DataBoundItem as DataRowView;
            if (row == null) return;
            try
            {
                StockWriteOff operation = StockWriteOffRepository.Get(Convert.ToInt64(row["write_off_id"]));
                if (operation == null)
                    Navigation.Warn("Списание не найдено. Обновите журнал.");
                else
                    OpenAct(operation);
            }
            catch (Exception ex)
            {
                Navigation.Error("Не удалось открыть акт:\r\n" + ex.Message);
            }
        }

        private static void OpenAct(StockWriteOff operation)
        {
            try
            {
                string path = StockWriteOffDocument.Save(operation);
                string error;
                if (!WordDocument.TryOpen(path, out error))
                    Navigation.Warn(error);
            }
            catch (Exception ex)
            {
                Navigation.Warn("Списание сохранено. Акт можно открыть повторно из журнала.\r\n" + ex.Message);
            }
        }
    }
}
