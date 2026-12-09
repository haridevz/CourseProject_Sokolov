using System;
using System.ComponentModel;
using System.Data;
using System.Windows.Forms;
using CourseProject_Sokolov.Data;
using CourseProject_Sokolov.Models;
using CourseProject_Sokolov.Services;
using CourseProject_Sokolov.UI;

namespace CourseProject_Sokolov.Forms
{
    public partial class FormOrderNew : Form
    {
        private DataTable _catalog;
        private DataView _catalogView;
        private readonly BindingList<CartLine> _cart = new BindingList<CartLine>();

        private string _clientPhone = string.Empty;
        private string _clientName = string.Empty;
        private DiscountInfo _discount = new DiscountInfo();
        private bool _loading;

        public FormOrderNew()
        {
            InitializeComponent();

            AppTheme.MakePrimary(buttonSubmit);
            AppTheme.MakeSecondary(buttonCancel);
            AppTheme.MakePrimary(buttonAddToCart);
            AppTheme.MakeSecondary(buttonRemoveFromCart);
            AppTheme.MakeSecondary(buttonPlus);
            AppTheme.MakeSecondary(buttonMinus);
            AppTheme.MakeSecondary(buttonPickClient);
            AppTheme.StyleGrid(gridCatalog);
            AppTheme.StyleGrid(gridCart);
        }

        private void FormOrderNew_Load(object sender, EventArgs e)
        {
            Navigation.FitToScreen(this);
            labelUser.Text = Session.Caption;

            _loading = true;

            labelNumberValue.Text = "№ " + OrderRepository.NextOrderId();
            labelAcceptedValue.Text = DateTime.Today.ToString("dd.MM.yyyy");

            dateCompleted.MinDate = DateTime.Today;
            dateCompleted.Value = DateTime.Today;

            DataTable categories = LookupRepository.Categories();
            DataRow all = categories.NewRow();
            all["category_id"] = 0;
            all["name"] = "— все категории —";
            categories.Rows.InsertAt(all, 0);
            comboCategory.DisplayMember = "name";
            comboCategory.ValueMember = "category_id";
            comboCategory.DataSource = categories;

            gridCart.AutoGenerateColumns = false;
            BuildCartColumns();
            gridCart.DataSource = _cart;

            _loading = false;

            LoadCatalog();
            RecalculateTotals();
            UpdateButtons();
        }

        private void LoadCatalog()
        {
            _catalog = ProductRepository.GetAvailable();
            _catalogView = new DataView(_catalog);
            gridCatalog.DataSource = _catalogView;
            ConfigureCatalogColumns();
            ApplyCatalogFilter();
        }

        private void ConfigureCatalogColumns()
        {
            if (gridCatalog.Columns.Count == 0) return;

            gridCatalog.Columns["article"].HeaderText = "Артикул";
            gridCatalog.Columns["article"].Width = 100;
            gridCatalog.Columns["name"].HeaderText = "Наименование";
            gridCatalog.Columns["name"].AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill;
            gridCatalog.Columns["category"].HeaderText = "Категория";
            gridCatalog.Columns["category"].Width = 110;
            gridCatalog.Columns["price"].HeaderText = "Цена, руб.";
            gridCatalog.Columns["price"].Width = 100;
            gridCatalog.Columns["price"].DefaultCellStyle.Format = "N2";
            gridCatalog.Columns["price"].DefaultCellStyle.Alignment =
                DataGridViewContentAlignment.MiddleRight;
            gridCatalog.Columns["quantity"].HeaderText = "Остаток";
            gridCatalog.Columns["quantity"].Width = 80;
        }

        private void BuildCartColumns()
        {
            gridCart.Columns.Clear();
            gridCart.Columns.Add(TextColumn("Article", "Артикул", 90));
            gridCart.Columns.Add(TextColumn("Name", "Наименование", 0));
            gridCart.Columns.Add(TextColumn("Quantity", "Кол-во", 70));

            DataGridViewTextBoxColumn price = TextColumn("Price", "Цена, руб.", 100);
            price.DefaultCellStyle.Format = "N2";
            price.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
            gridCart.Columns.Add(price);

            DataGridViewTextBoxColumn sum = TextColumn("Sum", "Сумма, руб.", 110);
            sum.DefaultCellStyle.Format = "N2";
            sum.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
            gridCart.Columns.Add(sum);

            gridCart.Columns[1].AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill;
        }

        private static DataGridViewTextBoxColumn TextColumn(string property, string header, int width)
        {
            var column = new DataGridViewTextBoxColumn();
            column.DataPropertyName = property;
            column.HeaderText = header;
            column.Name = property;
            if (width > 0) column.Width = width;
            return column;
        }

        private void ApplyCatalogFilter()
        {
            if (_loading || _catalogView == null) return;

            string search = InputRules.Normalize(textSearch.Text).Replace("'", "''");
            int categoryId = comboCategory.SelectedValue == null
                ? 0 : Convert.ToInt32(comboCategory.SelectedValue);

            string filter = string.Empty;
            if (search.Length > 0) filter = "name LIKE '%" + search + "%'";
            if (categoryId > 0)
            {
                string categoryName = comboCategory.Text.Replace("'", "''");
                filter += (filter.Length > 0 ? " AND " : string.Empty) +
                          "category = '" + categoryName + "'";
            }

            _catalogView.RowFilter = filter;
        }

        private void textSearch_TextChanged(object sender, EventArgs e)
        {
            InputRules.CapitalizeFirst(sender, e);
            ApplyCatalogFilter();
        }

        private void textSearch_Enter(object sender, EventArgs e)
        {
            InputRules.SwitchToRussian(sender, e);
        }

        private void textSearch_KeyPress(object sender, KeyPressEventArgs e)
        {
            InputRules.ProductNameKeyPress(sender, e);
        }

        private void comboCategory_SelectedIndexChanged(object sender, EventArgs e)
        {
            ApplyCatalogFilter();
        }

        private void gridCatalog_SelectionChanged(object sender, EventArgs e)
        {
            UpdateButtons();
        }

        private void gridCatalog_CellDoubleClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex >= 0) AddSelectedToCart();
        }

        private void buttonAddToCart_Click(object sender, EventArgs e)
        {
            AddSelectedToCart();
        }

        private void AddSelectedToCart()
        {
            if (gridCatalog.CurrentRow == null) return;
            DataRowView row = gridCatalog.CurrentRow.DataBoundItem as DataRowView;
            if (row == null) return;

            string article = Convert.ToString(row["article"]);
            int stock = Convert.ToInt32(row["quantity"]);

            CartLine line = FindInCart(article);
            if (line == null)
            {
                _cart.Add(new CartLine
                {
                    Article = article,
                    Name = Convert.ToString(row["name"]),
                    Price = Convert.ToDecimal(row["price"]),
                    Quantity = 1,
                    InStock = stock
                });
            }
            else
            {
                if (line.Quantity >= stock)
                {
                    Navigation.Warn("На складе осталось " + stock + " шт. товара «" +
                                    line.Name + "».");
                    return;
                }
                line.Quantity++;
                _cart.ResetItem(_cart.IndexOf(line));
            }

            RecalculateTotals();
            UpdateButtons();
        }

        private CartLine FindInCart(string article)
        {
            foreach (CartLine line in _cart)
                if (line.Article == article)
                    return line;
            return null;
        }

        private void buttonPlus_Click(object sender, EventArgs e)
        {
            CartLine line = SelectedCartLine();
            if (line == null) return;

            if (line.Quantity >= line.InStock)
            {
                Navigation.Warn("На складе осталось " + line.InStock + " шт. товара «" +
                                line.Name + "».");
                return;
            }

            line.Quantity++;
            _cart.ResetItem(_cart.IndexOf(line));
            RecalculateTotals();
        }

        private void buttonMinus_Click(object sender, EventArgs e)
        {
            CartLine line = SelectedCartLine();
            if (line == null) return;

            line.Quantity--;
            if (line.Quantity <= 0) _cart.Remove(line);
            else _cart.ResetItem(_cart.IndexOf(line));

            RecalculateTotals();
            UpdateButtons();
        }

        private void buttonRemoveFromCart_Click(object sender, EventArgs e)
        {
            CartLine line = SelectedCartLine();
            if (line == null) return;

            _cart.Remove(line);
            RecalculateTotals();
            UpdateButtons();
        }

        private CartLine SelectedCartLine()
        {
            if (gridCart.CurrentRow == null) return null;
            return gridCart.CurrentRow.DataBoundItem as CartLine;
        }

        private void gridCart_SelectionChanged(object sender, EventArgs e)
        {
            UpdateButtons();
        }

        private void buttonPickClient_Click(object sender, EventArgs e)
        {
            using (var form = new FormClients(true))
            {
                Hide();
                DialogResult result = form.ShowDialog(this);
                Show();
                Activate();

                if (result != DialogResult.OK || string.IsNullOrEmpty(form.PickedPhone))
                    return;

                _clientPhone = form.PickedPhone;
                _clientName = form.PickedName;
                labelClientValue.Text = _clientName + ", тел. " +
                                        PersonalData.FormatPhone(_clientPhone);
            }

            RecalculateTotals();
            UpdateButtons();
        }

        private void RecalculateTotals()
        {
            decimal subtotal = 0m;
            foreach (CartLine line in _cart)
                subtotal += line.Sum;

            _discount = _clientPhone.Length == 0
                ? new DiscountInfo()
                : DiscountService.Calculate(_clientPhone, DateTime.Today);

            decimal total = DiscountService.ApplyDiscount(subtotal, _discount.Percent);

            labelSubtotalValue.Text = subtotal.ToString("N2") + " руб.";
            labelDiscountValue.Text = _discount.Percent.ToString("0.#") + " %  (−" +
                                      (subtotal - total).ToString("N2") + " руб.)";
            labelTotalValue.Text = total.ToString("N2") + " руб.";
            labelCartTitle.Text = "Корзина заказа — позиций: " + _cart.Count;

            labelDiscountHint.Text = _clientPhone.Length == 0
                ? "Выберите клиента — после этого будет рассчитана скидка.\r\n" +
                  "Условия: 5 % постоянному клиенту, 10 % при оформлении в субботу, " +
                  "вместе — не более 15 %."
                : _discount.Explanation + "\r\n" +
                  "Условия: 5 % постоянному клиенту, 10 % при оформлении в субботу, " +
                  "вместе — не более 15 %.";
        }

        private void UpdateButtons()
        {
            buttonAddToCart.Enabled = gridCatalog.CurrentRow != null;

            bool hasCartSelection = SelectedCartLine() != null;
            buttonPlus.Enabled = hasCartSelection;
            buttonMinus.Enabled = hasCartSelection;
            buttonRemoveFromCart.Enabled = hasCartSelection;

            buttonSubmit.Enabled = _cart.Count > 0 && _clientPhone.Length > 0;
        }

        private void buttonSubmit_Click(object sender, EventArgs e)
        {
            if (_cart.Count == 0 || _clientPhone.Length == 0) return;

            decimal subtotal = 0m;
            foreach (CartLine line in _cart)
                subtotal += line.Sum;
            decimal total = DiscountService.ApplyDiscount(subtotal, _discount.Percent);

            if (!Navigation.Ask("Оформить заказ на сумму " + total.ToString("N2") + " руб.?"))
                return;

            bool printReceipt = Navigation.Ask("Открыть чек для печати после оформления заказа?");
            DateTime completed = printReceipt ? DateTime.Today : dateCompleted.Value.Date;

            var lines = new System.Collections.Generic.List<CartLine>(_cart);
            string error;
            int orderId = OrderRepository.Create(_clientPhone, Session.User.UserId,
                                                 DateTime.Today, completed,
                                                 _discount.Percent, total, lines, out error);
            if (orderId == 0)
            {
                Navigation.Error("Не удалось оформить заказ:\r\n" + error);
                return;
            }

            if (printReceipt)
            {
                OrderRepository.Complete(orderId);

                bool receiptOpened;
                Cursor = Cursors.WaitCursor;
                try
                {
                    receiptOpened = WordReceiptService.OpenReceipt(orderId, out error);
                }
                finally
                {
                    Cursor = Cursors.Default;
                }

                if (receiptOpened)
                    Navigation.Done("Заказ № " + orderId + " оформлен.");
                else
                    Navigation.Warn("Заказ № " + orderId + " оформлен. Не удалось открыть чек:\r\n" +
                                    error);
            }
            else
            {
                Navigation.Done("Заказ № " + orderId + " оформлен.");
            }

            Close();
        }

        private void buttonCancel_Click(object sender, EventArgs e)
        {
            if (_cart.Count > 0 && !Navigation.Ask("Отменить оформление заказа?\r\n" +
                                                   "Содержимое корзины будет потеряно."))
                return;
            Close();
        }
    }
}
