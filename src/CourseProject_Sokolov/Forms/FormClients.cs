using System;
using System.Data;
using System.Windows.Forms;
using CourseProject_Sokolov.Data;
using CourseProject_Sokolov.Services;
using CourseProject_Sokolov.UI;

namespace CourseProject_Sokolov.Forms
{
    public partial class FormClients : Form
    {
        private DataTable _clients;
        private DataView _view;

        private string _selectedPhone = string.Empty;
        private string _selectedName = string.Empty;

        public string PickedPhone { get; private set; }

        public string PickedName { get; private set; }

        public FormClients() : this(false)
        {
        }

        public FormClients(bool pickMode)
        {
            InitializeComponent();

            AppTheme.MakePrimary(pickMode ? buttonSelect : buttonAdd);
            if (pickMode) AppTheme.MakeSecondary(buttonAdd);
            AppTheme.MakeSecondary(buttonEdit);
            AppTheme.MakeSecondary(buttonDelete);
            AppTheme.MakeSecondary(buttonClear);
            AppTheme.MakeSecondary(buttonMenu);
            AppTheme.StyleGrid(gridClients);

            buttonSelect.Visible = pickMode;
            if (pickMode)
            {
                buttonMenu.Text = "Отмена";
                labelSubtitle.Text = "Выбор клиента для заказа";
            }
        }

        private void FormClients_Load(object sender, EventArgs e)
        {
            Navigation.FitToScreen(this);
            labelUser.Text = Session.Caption;
            LoadData();
        }

        private void LoadData()
        {
            _clients = ClientRepository.GetAll();

            _clients.Columns.Add("phone_view", typeof(string));
            RefreshPhoneView();

            _view = new DataView(_clients);
            gridClients.DataSource = _view;
            ConfigureColumns();

            ApplySearch();
            ClearSelection();
        }

        private void RefreshPhoneView()
        {
            bool full = checkShowPhone.Checked;
            foreach (DataRow row in _clients.Rows)
            {
                string digits = Convert.ToString(row["phone"]);
                row["phone_view"] = full ? PersonalData.FormatPhone(digits)
                                         : PersonalData.MaskPhone(digits);
            }
        }

        private void ConfigureColumns()
        {
            if (gridClients.Columns.Count == 0) return;

            gridClients.Columns["phone"].Visible = false;
            gridClients.Columns["phone_view"].HeaderText = "Телефон";
            gridClients.Columns["phone_view"].Width = 180;
            gridClients.Columns["phone_view"].DisplayIndex = 0;
            gridClients.Columns["full_name"].HeaderText = "ФИО клиента";
            gridClients.Columns["full_name"].AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill;
            gridClients.Columns["orders_count"].HeaderText = "Заказов";
            gridClients.Columns["orders_count"].Width = 90;
        }

        private void ApplySearch()
        {
            string digits = PersonalData.OnlyDigits(maskSearch.Text);
            _view.RowFilter = digits.Length == 0 ? string.Empty : "phone LIKE '" + digits + "%'";

            labelCount.Text = "Записей в базе данных: " + _clients.Rows.Count +
                              (digits.Length > 0 ? " · найдено: " + _view.Count : string.Empty);
        }

        private void maskSearch_TextChanged(object sender, EventArgs e)
        {
            ApplySearch();
        }

        private void checkShowPhone_CheckedChanged(object sender, EventArgs e)
        {
            RefreshPhoneView();
            gridClients.Refresh();
        }

        private void gridClients_SelectionChanged(object sender, EventArgs e)
        {
            if (gridClients.CurrentRow == null)
            {
                ClearSelection();
                return;
            }

            DataRowView row = gridClients.CurrentRow.DataBoundItem as DataRowView;
            if (row == null) return;

            _selectedPhone = Convert.ToString(row["phone"]);
            _selectedName = Convert.ToString(row["full_name"]);

            textFullName.Text = _selectedName;
            maskPhone.Text = _selectedPhone;

            UpdateButtons();
        }

        private void ClearSelection()
        {
            _selectedPhone = string.Empty;
            _selectedName = string.Empty;
            textFullName.Clear();
            maskPhone.Clear();
            UpdateButtons();
        }

        private void UpdateButtons()
        {
            string fio = InputRules.Normalize(textFullName.Text);
            string phone = PersonalData.OnlyDigits(maskPhone.Text);
            bool filled = fio.Length > 0 && phone.Length == 10;

            buttonAdd.Enabled = filled;
            buttonDelete.Enabled = _selectedPhone.Length > 0;
            buttonSelect.Enabled = _selectedPhone.Length > 0;
            buttonEdit.Enabled = _selectedPhone.Length > 0 && filled &&
                                 (fio != _selectedName || phone != _selectedPhone);
        }

        private void buttonAdd_Click(object sender, EventArgs e)
        {
            string fio = InputRules.Normalize(textFullName.Text);
            string phone = PersonalData.OnlyDigits(maskPhone.Text);

            if (!Validate(fio, phone)) return;
            if (ClientRepository.Exists(phone))
            {
                Navigation.Warn("Клиент с номером " + PersonalData.FormatPhone(phone) +
                                " уже есть в базе.");
                return;
            }

            ClientRepository.Insert(phone, fio);
            LoadData();
            Navigation.Done("Клиент «" + fio + "» добавлен.");
        }

        private void buttonEdit_Click(object sender, EventArgs e)
        {
            string fio = InputRules.Normalize(textFullName.Text);
            string phone = PersonalData.OnlyDigits(maskPhone.Text);

            if (!Validate(fio, phone)) return;
            if (phone != _selectedPhone && ClientRepository.Exists(phone))
            {
                Navigation.Warn("Клиент с номером " + PersonalData.FormatPhone(phone) +
                                " уже есть в базе.");
                return;
            }

            ClientRepository.Update(_selectedPhone, phone, fio);
            LoadData();
            Navigation.Done("Данные клиента обновлены.");
        }

        private void buttonDelete_Click(object sender, EventArgs e)
        {
            if (_selectedPhone.Length == 0) return;

            if (ClientRepository.HasOrders(_selectedPhone))
            {
                Navigation.Warn("Клиента «" + _selectedName + "» удалить нельзя: " +
                                "на него оформлены заказы.");
                return;
            }
            if (!Navigation.ConfirmDelete("клиента «" + _selectedName + "»")) return;

            ClientRepository.Delete(_selectedPhone);
            LoadData();
            Navigation.Done("Клиент удалён.");
        }

        private void buttonClear_Click(object sender, EventArgs e)
        {
            gridClients.ClearSelection();
            ClearSelection();
            textFullName.Focus();
        }

        private void buttonSelect_Click(object sender, EventArgs e)
        {
            if (_selectedPhone.Length == 0) return;

            PickedPhone = _selectedPhone;
            PickedName = _selectedName;
            DialogResult = DialogResult.OK;
            Close();
        }

        private bool Validate(string fio, string phone)
        {
            if (fio.Split(' ').Length < 2)
            {
                Navigation.Warn("Укажите фамилию и имя клиента — не менее двух слов.");
                return false;
            }
            if (!PersonalData.IsValidPhone(phone))
            {
                Navigation.Warn("Введите номер телефона полностью.");
                return false;
            }
            return true;
        }

        private void textFullName_Enter(object sender, EventArgs e)
        {
            InputRules.SwitchToRussian(sender, e);
        }

        private void textFullName_KeyPress(object sender, KeyPressEventArgs e)
        {
            InputRules.FullNameKeyPress(sender, e);
        }

        private void textFullName_TextChanged(object sender, EventArgs e)
        {
            InputRules.CapitalizeWords(sender, e);
            UpdateButtons();
        }

        private void maskPhone_TextChanged(object sender, EventArgs e)
        {
            UpdateButtons();
        }

        private void buttonMenu_Click(object sender, EventArgs e)
        {
            Close();
        }
    }
}
