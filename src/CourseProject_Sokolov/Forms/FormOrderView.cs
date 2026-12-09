using System;
using System.Data;
using System.Windows.Forms;
using CourseProject_Sokolov.Data;
using CourseProject_Sokolov.Models;
using CourseProject_Sokolov.Services;
using CourseProject_Sokolov.UI;

namespace CourseProject_Sokolov.Forms
{
    public partial class FormOrderView : Form
    {
        private readonly int _orderId;
        private int _statusId;
        private decimal _subtotal;

        public FormOrderView() : this(0)
        {
        }

        public FormOrderView(int orderId)
        {
            InitializeComponent();
            _orderId = orderId;

            AppTheme.MakePrimary(buttonComplete);
            AppTheme.MakeSecondary(buttonCancelOrder);
            AppTheme.MakeSecondary(buttonPrint);
            AppTheme.MakeSecondary(buttonBack);
            AppTheme.StyleGrid(gridItems);
        }

        private void FormOrderView_Load(object sender, EventArgs e)
        {
            Navigation.FitToScreen(this);
            labelUser.Text = Session.Caption;

            buttonComplete.Visible = Session.CanCompleteOrder;
            buttonCancelOrder.Visible = Session.CanCancelOrder;

            LoadOrder();
        }

        private void LoadOrder()
        {
            DataRow header = OrderRepository.GetHeader(_orderId);
            if (header == null)
            {
                Navigation.Warn("Заказ № " + _orderId + " не найден.");
                Close();
                return;
            }

            labelTitle.Text = "Заказ № " + _orderId;
            labelClientValue.Text = Convert.ToString(header["client_name"]);
            labelPhoneValue.Text = PersonalData.FormatPhone(Convert.ToString(header["client_phone"]));
            labelSellerValue.Text = Convert.ToString(header["seller_name"]);
            labelAcceptedValue.Text = Convert.ToDateTime(header["accepted_at"]).ToString("dd.MM.yyyy");
            labelCompletedValue.Text = Convert.ToDateTime(header["completed_at"]).ToString("dd.MM.yyyy");

            _statusId = Convert.ToInt32(header["status_id"]);
            labelStatusValue.Text = Convert.ToString(header["status_name"]);
            labelStatusValue.BackColor = AppTheme.StatusColor(_statusId);

            DataTable items = OrderRepository.GetItems(_orderId);
            gridItems.DataSource = items;
            ConfigureColumns();

            _subtotal = 0m;
            foreach (DataRow row in items.Rows)
                _subtotal += Convert.ToDecimal(row["line_total"]);

            decimal discount = Convert.ToDecimal(header["discount_percent"]);
            decimal total = Convert.ToDecimal(header["total"]);

            labelItemsCount.Text = "Позиций в заказе: " + items.Rows.Count;
            labelSubtotalValue.Text = _subtotal.ToString("N2") + " руб.";
            labelDiscountValue.Text = discount.ToString("0.#") + " %  (−" +
                                      (_subtotal - total).ToString("N2") + " руб.)";
            labelTotalValue.Text = total.ToString("N2") + " руб.";

            UpdateButtons();
        }

        private void ConfigureColumns()
        {
            if (gridItems.Columns.Count == 0) return;

            gridItems.Columns["article"].HeaderText = "Артикул";
            gridItems.Columns["article"].Width = 110;
            gridItems.Columns["name"].HeaderText = "Наименование";
            gridItems.Columns["name"].AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill;
            gridItems.Columns["category"].HeaderText = "Категория";
            gridItems.Columns["category"].Width = 130;
            gridItems.Columns["quantity"].HeaderText = "Кол-во";
            gridItems.Columns["quantity"].Width = 80;
            gridItems.Columns["unit_price"].HeaderText = "Цена, руб.";
            gridItems.Columns["unit_price"].Width = 120;
            gridItems.Columns["unit_price"].DefaultCellStyle.Format = "N2";
            gridItems.Columns["unit_price"].DefaultCellStyle.Alignment =
                DataGridViewContentAlignment.MiddleRight;
            gridItems.Columns["line_total"].HeaderText = "Сумма, руб.";
            gridItems.Columns["line_total"].Width = 130;
            gridItems.Columns["line_total"].DefaultCellStyle.Format = "N2";
            gridItems.Columns["line_total"].DefaultCellStyle.Alignment =
                DataGridViewContentAlignment.MiddleRight;
        }

        private void UpdateButtons()
        {
            bool inProgress = _statusId == StatusId.Accepted;
            buttonComplete.Enabled = inProgress && Session.CanCompleteOrder;
            buttonCancelOrder.Enabled = inProgress && Session.CanCancelOrder;
        }

        private void buttonComplete_Click(object sender, EventArgs e)
        {
            if (!Session.CanCompleteOrder || _statusId != StatusId.Accepted) return;
            if (!Navigation.Ask("Завершить заказ № " + _orderId + "?\r\n" +
                                "Датой выполнения будет проставлена сегодняшняя дата.")) return;

            OrderRepository.Complete(_orderId);
            Navigation.Done("Заказ № " + _orderId + " выполнен.");
            LoadOrder();
        }

        private void buttonCancelOrder_Click(object sender, EventArgs e)
        {
            if (!Session.CanCancelOrder || _statusId != StatusId.Accepted) return;
            if (!Navigation.Ask("Отменить заказ № " + _orderId + "?\r\n" +
                                "Товары из заказа вернутся на склад.")) return;

            string error;
            if (!OrderRepository.Cancel(_orderId, out error))
            {
                Navigation.Error("Не удалось отменить заказ:\r\n" + error);
                return;
            }

            Navigation.Done("Заказ № " + _orderId + " отменён, товары возвращены на склад.");
            LoadOrder();
        }

        private void buttonPrint_Click(object sender, EventArgs e)
        {
            string path;
            string error;

            Cursor = Cursors.WaitCursor;
            try
            {
                if (!WordReceiptService.BuildReceipt(_orderId, out path, out error))
                {
                    Navigation.Error("Не удалось сформировать чек:\r\n" + error);
                    return;
                }
            }
            finally
            {
                Cursor = Cursors.Default;
            }

            Navigation.Done("Чек сформирован:\r\n" + path);
        }

        private void buttonBack_Click(object sender, EventArgs e)
        {
            Close();
        }
    }
}
