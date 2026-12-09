using System;
using System.Data;
using System.Text;
using System.Windows.Forms;
using CourseProject_Sokolov.Data;
using CourseProject_Sokolov.Models;
using CourseProject_Sokolov.Services;
using CourseProject_Sokolov.UI;

namespace CourseProject_Sokolov.Forms
{
    public partial class FormOrders : Form
    {
        private DataTable _orders;
        private DataView _view;
        private Paginator _pager;
        private bool _loading;

        private int _selectedOrderId;

        public FormOrders()
        {
            InitializeComponent();

            AppTheme.MakePrimary(buttonView);
            AppTheme.MakeSecondary(buttonReport);
            AppTheme.MakeSecondary(buttonResetFilter);
            AppTheme.MakeSecondary(buttonPrevious);
            AppTheme.MakeSecondary(buttonNext);
            AppTheme.MakeSecondary(buttonMenu);
            AppTheme.StyleGrid(gridOrders);
        }

        private void FormOrders_Load(object sender, EventArgs e)
        {
            Navigation.FitToScreen(this);
            labelUser.Text = Session.Caption;

            labelRevenue.Visible = Session.CanSeeRevenue;
            buttonReport.Visible = Session.CanSeeRevenue;

            _loading = true;

            DataTable sellers = LookupRepository.Sellers();
            DataRow all = sellers.NewRow();
            all["user_id"] = 0;
            all["full_name"] = "— все сотрудники —";
            sellers.Rows.InsertAt(all, 0);
            comboSeller.DisplayMember = "full_name";
            comboSeller.ValueMember = "user_id";
            comboSeller.DataSource = sellers;

            comboSort.SelectedIndex = 0;
            ResetPeriod();

            _loading = false;
            LoadData();
        }

        private void ResetPeriod()
        {
            object minDate = Db.Scalar("SELECT MIN(accepted_at) FROM orders;");
            dateFrom.Value = minDate == null ? DateTime.Today.AddYears(-1)
                                             : Convert.ToDateTime(minDate);
            dateTo.Value = DateTime.Today;
        }

        private void LoadData()
        {
            _orders = OrderRepository.GetAll();
            _view = new DataView(_orders);
            _pager = new Paginator(_view);
            ApplyFilters();
        }

        private void ApplyFilters(bool resetPage = true)
        {
            if (_loading || _view == null) return;

            var conditions = new StringBuilder();

            string search = textSearch.Text.Trim();
            if (search.Length > 0)
                conditions.Append("Convert(order_id, 'System.String') LIKE '" + search + "%'");

            int sellerId = comboSeller.SelectedValue == null
                ? 0 : Convert.ToInt32(comboSeller.SelectedValue);
            if (sellerId > 0)
                Append(conditions, "seller_id = " + sellerId);

            DateTime from = dateFrom.Value.Date;
            DateTime to = dateTo.Value.Date;
            Append(conditions, "accepted_at >= #" + from.ToString("MM/dd/yyyy") + "#");
            Append(conditions, "accepted_at <= #" + to.ToString("MM/dd/yyyy") + "#");

            string statuses = SelectedStatuses();
            if (statuses.Length == 0)
                Append(conditions, "1 = 0");
            else
                Append(conditions, "status_id IN (" + statuses + ")");

            _view.RowFilter = conditions.ToString();
            _view.Sort = CurrentSort();

            if (resetPage) _pager.First();
            ShowPage();
        }

        private static void Append(StringBuilder builder, string condition)
        {
            if (builder.Length > 0) builder.Append(" AND ");
            builder.Append(condition);
        }

        private string SelectedStatuses()
        {
            var parts = new StringBuilder();
            if (checkAccepted.Checked) parts.Append(StatusId.Accepted);
            if (checkCompleted.Checked)
            {
                if (parts.Length > 0) parts.Append(',');
                parts.Append(StatusId.Completed);
            }
            if (checkCancelled.Checked)
            {
                if (parts.Length > 0) parts.Append(',');
                parts.Append(StatusId.Cancelled);
            }
            return parts.ToString();
        }

        private string CurrentSort()
        {
            switch (comboSort.SelectedIndex)
            {
                case 1: return "order_id ASC";
                case 2: return "total ASC";
                case 3: return "total DESC";
                case 4: return "accepted_at DESC";
                default: return "order_id DESC";
            }
        }

        private void ShowPage()
        {
            gridOrders.DataSource = _pager.CurrentPage();
            ConfigureColumns();
            PaintRows();

            labelPage.Text = _pager.Describe();
            _pager.BindButtons(buttonPrevious, buttonNext);
            labelCount.Text = "Заказов в базе данных: " + _pager.TotalCount +
                              " · отобрано: " + _pager.FilteredCount;

            if (Session.CanSeeRevenue)
                labelRevenue.Text = "Выручка по отобранным данным: " +
                                    CalculateRevenue().ToString("N2") + " руб.";

            UpdateButtons();
        }

        private decimal CalculateRevenue()
        {
            decimal sum = 0m;
            for (int i = 0; i < _view.Count; i++)
                if (Convert.ToInt32(_view[i]["status_id"]) == StatusId.Completed)
                    sum += Convert.ToDecimal(_view[i]["total"]);
            return sum;
        }

        private void ConfigureColumns()
        {
            if (gridOrders.Columns.Count == 0) return;

            gridOrders.Columns["order_id"].HeaderText = "№";
            gridOrders.Columns["order_id"].Width = 60;
            gridOrders.Columns["client_name"].HeaderText = "ФИО клиента";
            gridOrders.Columns["client_name"].AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill;
            gridOrders.Columns["accepted_at"].HeaderText = "Дата приёма";
            gridOrders.Columns["accepted_at"].Width = 120;
            gridOrders.Columns["accepted_at"].DefaultCellStyle.Format = "dd.MM.yyyy";
            gridOrders.Columns["completed_at"].HeaderText = "Дата выполнения";
            gridOrders.Columns["completed_at"].Width = 140;
            gridOrders.Columns["completed_at"].DefaultCellStyle.Format = "dd.MM.yyyy";
            gridOrders.Columns["seller_name"].HeaderText = "ФИО продавца";
            gridOrders.Columns["seller_name"].Width = 210;
            gridOrders.Columns["status_name"].HeaderText = "Статус";
            gridOrders.Columns["status_name"].Width = 110;
            gridOrders.Columns["total"].HeaderText = "Стоимость, руб.";
            gridOrders.Columns["total"].Width = 140;
            gridOrders.Columns["total"].DefaultCellStyle.Format = "N2";
            gridOrders.Columns["total"].DefaultCellStyle.Alignment =
                DataGridViewContentAlignment.MiddleRight;

            gridOrders.Columns["client_phone"].HeaderText = "Телефон";
            gridOrders.Columns["client_phone"].Width = 150;
            gridOrders.Columns["client_phone"].DisplayIndex = 2;

            gridOrders.Columns["seller_id"].Visible = false;
            gridOrders.Columns["status_id"].Visible = false;
            gridOrders.Columns["discount_percent"].Visible = false;
            gridOrders.Columns["items_count"].Visible = false;
        }

        private void PaintRows()
        {
            foreach (DataGridViewRow row in gridOrders.Rows)
            {
                DataRowView source = row.DataBoundItem as DataRowView;
                if (source == null) continue;

                row.DefaultCellStyle.BackColor =
                    AppTheme.StatusColor(Convert.ToInt32(source["status_id"]));

                row.Cells["client_phone"].Value =
                    PersonalData.MaskPhone(Convert.ToString(source["client_phone"]));
            }
        }

        private void Filter_Changed(object sender, EventArgs e)
        {
            if (_loading) return;

            if (dateFrom.Value.Date > dateTo.Value.Date)
            {
                _loading = true;
                if (sender == dateFrom) dateTo.Value = dateFrom.Value;
                else dateFrom.Value = dateTo.Value;
                _loading = false;
            }
            ApplyFilters();
        }

        private void textSearch_TextChanged(object sender, EventArgs e)
        {
            ApplyFilters();
        }

        private void textSearch_KeyPress(object sender, KeyPressEventArgs e)
        {
            InputRules.DigitsKeyPress(sender, e);
        }

        private void comboSort_SelectedIndexChanged(object sender, EventArgs e)
        {
            ApplyFilters(false);
        }

        private void buttonResetFilter_Click(object sender, EventArgs e)
        {
            _loading = true;
            textSearch.Clear();
            comboSeller.SelectedIndex = 0;
            checkAccepted.Checked = true;
            checkCompleted.Checked = true;
            checkCancelled.Checked = true;
            comboSort.SelectedIndex = 0;
            ResetPeriod();
            _loading = false;
            ApplyFilters();
        }

        private void buttonPrevious_Click(object sender, EventArgs e)
        {
            _pager.Previous();
            ShowPage();
        }

        private void buttonNext_Click(object sender, EventArgs e)
        {
            _pager.Next();
            ShowPage();
        }

        private void gridOrders_SelectionChanged(object sender, EventArgs e)
        {
            _selectedOrderId = 0;
            if (gridOrders.CurrentRow != null)
            {
                DataRowView row = gridOrders.CurrentRow.DataBoundItem as DataRowView;
                if (row != null) _selectedOrderId = Convert.ToInt32(row["order_id"]);
            }
            UpdateButtons();
        }

        private void UpdateButtons()
        {
            buttonView.Enabled = _selectedOrderId > 0;
            buttonReport.Enabled = _pager != null && _pager.FilteredCount > 0;
        }

        private void gridOrders_CellDoubleClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex >= 0) OpenOrder();
        }

        private void buttonView_Click(object sender, EventArgs e)
        {
            OpenOrder();
        }

        private void OpenOrder()
        {
            if (_selectedOrderId == 0) return;

            Navigation.ShowModal(this, new FormOrderView(_selectedOrderId));

            int page = _pager.PageNumber;
            LoadData();
            _pager.GoTo(page);
            ShowPage();
        }

        private void buttonReport_Click(object sender, EventArgs e)
        {
            if (!Session.CanSeeRevenue) return;
            if (_view.Count == 0)
            {
                Navigation.Warn("Нет данных для отчета: измените условия отбора.");
                return;
            }

            string description = DescribeFilters();
            string path;
            string error;

            Cursor = Cursors.WaitCursor;
            try
            {
                bool ok = ExcelReportService.BuildOrdersReport(_view, description,
                                                              CalculateRevenue(), out path, out error);
                if (!ok)
                {
                    Navigation.Error("Не удалось сформировать отчет:\r\n" + error);
                    return;
                }
            }
            finally
            {
                Cursor = Cursors.Default;
            }

            Navigation.Done("Отчет сформирован:\r\n" + path);
        }

        private string DescribeFilters()
        {
            var parts = new StringBuilder();
            parts.Append("Период: ").Append(dateFrom.Value.ToString("dd.MM.yyyy"))
                 .Append(" — ").Append(dateTo.Value.ToString("dd.MM.yyyy"));

            if (comboSeller.SelectedIndex > 0)
                parts.Append("; продавец: ").Append(comboSeller.Text);

            var statuses = new StringBuilder();
            if (checkAccepted.Checked) statuses.Append("Принят");
            if (checkCompleted.Checked)
                statuses.Append(statuses.Length > 0 ? ", " : string.Empty).Append("Выполнен");
            if (checkCancelled.Checked)
                statuses.Append(statuses.Length > 0 ? ", " : string.Empty).Append("Отменен");
            parts.Append("; статусы: ").Append(statuses.Length > 0 ? statuses.ToString() : "не выбраны");

            if (textSearch.Text.Trim().Length > 0)
                parts.Append("; поиск по № ").Append(textSearch.Text.Trim());

            return parts.ToString();
        }

        private void buttonMenu_Click(object sender, EventArgs e)
        {
            Close();
        }
    }
}
