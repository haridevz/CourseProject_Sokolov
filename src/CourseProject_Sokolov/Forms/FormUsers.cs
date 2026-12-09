using System;
using System.Data;
using System.Windows.Forms;
using CourseProject_Sokolov.Data;
using CourseProject_Sokolov.Models;
using CourseProject_Sokolov.Services;
using CourseProject_Sokolov.UI;

namespace CourseProject_Sokolov.Forms
{
    public partial class FormUsers : Form
    {
        private DataTable _users;
        private DataView _view;

        private int _selectedId;
        private string _selectedName = string.Empty;
        private string _selectedLogin = string.Empty;
        private int _selectedRoleId;

        public FormUsers()
        {
            InitializeComponent();

            AppTheme.MakePrimary(buttonAdd);
            AppTheme.MakeSecondary(buttonEdit);
            AppTheme.MakeSecondary(buttonDelete);
            AppTheme.MakeSecondary(buttonClear);
            AppTheme.MakeSecondary(buttonGenerate);
            AppTheme.MakeSecondary(buttonMenu);
            AppTheme.StyleGrid(gridUsers);
        }

        private void FormUsers_Load(object sender, EventArgs e)
        {
            Navigation.FitToScreen(this);
            labelUser.Text = Session.Caption;

            comboRole.DisplayMember = "name";
            comboRole.ValueMember = "role_id";
            comboRole.DataSource = LookupRepository.Roles();

            LoadData();
        }

        private void LoadData()
        {
            _users = UserRepository.GetAll();
            _view = new DataView(_users);
            gridUsers.DataSource = _view;
            ConfigureColumns();

            ApplySearch();
            ClearSelection();
        }

        private void ConfigureColumns()
        {
            if (gridUsers.Columns.Count == 0) return;

            gridUsers.Columns["user_id"].HeaderText = "Код";
            gridUsers.Columns["user_id"].Width = 60;
            gridUsers.Columns["full_name"].HeaderText = "ФИО";
            gridUsers.Columns["full_name"].AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill;
            gridUsers.Columns["role"].HeaderText = "Роль";
            gridUsers.Columns["role"].Width = 180;
            gridUsers.Columns["login"].HeaderText = "Логин";
            gridUsers.Columns["login"].Width = 110;
            gridUsers.Columns["role_id"].Visible = false;
            gridUsers.Columns["orders_count"].Visible = false;
        }

        private void ApplySearch()
        {
            string query = InputRules.Normalize(textSearch.Text);
            _view.RowFilter = query.Length == 0
                ? string.Empty
                : "full_name LIKE '" + query.Replace("'", "''") + "%'";

            labelCount.Text = "Записей в базе данных: " + _users.Rows.Count +
                              (query.Length > 0 ? " · найдено: " + _view.Count : string.Empty);
        }

        private void textSearch_TextChanged(object sender, EventArgs e)
        {
            InputRules.CapitalizeWords(sender, e);
            ApplySearch();
        }

        private void textSearch_Enter(object sender, EventArgs e)
        {
            InputRules.SwitchToRussian(sender, e);
        }

        private void textSearch_KeyPress(object sender, KeyPressEventArgs e)
        {
            InputRules.FullNameKeyPress(sender, e);
        }

        private void gridUsers_SelectionChanged(object sender, EventArgs e)
        {
            if (gridUsers.CurrentRow == null)
            {
                ClearSelection();
                return;
            }

            DataRowView row = gridUsers.CurrentRow.DataBoundItem as DataRowView;
            if (row == null) return;

            _selectedId = Convert.ToInt32(row["user_id"]);
            _selectedName = Convert.ToString(row["full_name"]);
            _selectedLogin = Convert.ToString(row["login"]);
            _selectedRoleId = Convert.ToInt32(row["role_id"]);

            textFullName.Text = _selectedName;
            textLogin.Text = _selectedLogin;
            comboRole.SelectedValue = _selectedRoleId;
            textPassword.Clear();

            UpdateButtons();
        }

        private void ClearSelection()
        {
            _selectedId = 0;
            _selectedName = string.Empty;
            _selectedLogin = string.Empty;
            _selectedRoleId = 0;

            textFullName.Clear();
            textLogin.Clear();
            textPassword.Clear();
            if (comboRole.Items.Count > 0) comboRole.SelectedIndex = 0;

            UpdateButtons();
        }

        private void UpdateButtons()
        {
            string fio = InputRules.Normalize(textFullName.Text);
            string login = textLogin.Text.Trim();
            string password = textPassword.Text;

            bool filled = fio.Length > 0 && login.Length >= AuthService.MinLoginLength;

            buttonAdd.Enabled = filled && password.Length >= AuthService.MinPasswordLength;
            buttonDelete.Enabled = _selectedId > 0;

            bool changed = _selectedId > 0 &&
                           (fio != _selectedName ||
                            login != _selectedLogin ||
                            SelectedRoleId() != _selectedRoleId ||
                            password.Length > 0);
            buttonEdit.Enabled = filled && changed;
        }

        private int SelectedRoleId()
        {
            return comboRole.SelectedValue == null ? 0 : Convert.ToInt32(comboRole.SelectedValue);
        }

        private void buttonAdd_Click(object sender, EventArgs e)
        {
            string fio = InputRules.Normalize(textFullName.Text);
            string login = textLogin.Text.Trim();
            string password = textPassword.Text;

            if (!Validate(fio, login, password, true, 0)) return;

            UserRepository.Insert(fio, SelectedRoleId(), login, PasswordHasher.Hash(password));
            LoadData();
            Navigation.Done("Пользователь «" + fio + "» добавлен.");
        }

        private void buttonEdit_Click(object sender, EventArgs e)
        {
            string fio = InputRules.Normalize(textFullName.Text);
            string login = textLogin.Text.Trim();
            string password = textPassword.Text;

            if (!Validate(fio, login, password, password.Length > 0, _selectedId)) return;

            if (_selectedId == Session.User.UserId && SelectedRoleId() != _selectedRoleId)
            {
                Navigation.Warn("Нельзя изменить роль учетной записи, под которой выполнен вход.");
                return;
            }

            string hash = password.Length > 0 ? PasswordHasher.Hash(password) : null;
            UserRepository.Update(_selectedId, fio, SelectedRoleId(), login, hash);
            LoadData();
            Navigation.Done("Данные пользователя обновлены." +
                            (hash != null ? "\r\nПароль изменён." : string.Empty));
        }

        private void buttonDelete_Click(object sender, EventArgs e)
        {
            if (_selectedId == 0) return;

            if (_selectedId == Session.User.UserId)
            {
                Navigation.Warn("Нельзя удалить учетную запись, под которой выполнен вход.");
                return;
            }
            if (UserRepository.HasOrders(_selectedId))
            {
                Navigation.Warn("Пользователя «" + _selectedName + "» удалить нельзя: " +
                                "он оформил заказы, и они должны сохранить сведения о продавце.");
                return;
            }
            if (!Navigation.ConfirmDelete("пользователя «" + _selectedName + "»")) return;

            UserRepository.Delete(_selectedId);
            LoadData();
            Navigation.Done("Пользователь удалён.");
        }

        private void buttonClear_Click(object sender, EventArgs e)
        {
            gridUsers.ClearSelection();
            ClearSelection();
            textFullName.Focus();
        }

        private void buttonGenerate_Click(object sender, EventArgs e)
        {
            textPassword.Text = PasswordHasher.Generate(12);
            checkShowPassword.Checked = true;
        }

        private bool Validate(string fio, string login, string password,
                              bool checkPassword, int exceptId)
        {
            if (fio.Split(' ').Length < 2)
            {
                Navigation.Warn("Укажите фамилию и имя — не менее двух слов.");
                return false;
            }
            if (login.Length < AuthService.MinLoginLength || login.Length > AuthService.MaxLoginLength)
            {
                Navigation.Warn("Логин должен содержать от " + AuthService.MinLoginLength +
                                " до " + AuthService.MaxLoginLength + " символов.");
                return false;
            }
            if (UserRepository.LoginExists(login, exceptId))
            {
                Navigation.Warn("Логин «" + login + "» уже занят.");
                return false;
            }
            if (checkPassword &&
                (password.Length < AuthService.MinPasswordLength ||
                 password.Length > AuthService.MaxPasswordLength))
            {
                Navigation.Warn("Пароль должен содержать от " + AuthService.MinPasswordLength +
                                " до " + AuthService.MaxPasswordLength + " символов.");
                return false;
            }
            if (SelectedRoleId() == 0)
            {
                Navigation.Warn("Выберите роль пользователя.");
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

        private void textLogin_Enter(object sender, EventArgs e)
        {
            InputRules.SwitchToEnglish(sender, e);
        }

        private void textLogin_KeyPress(object sender, KeyPressEventArgs e)
        {
            InputRules.LoginKeyPress(sender, e);
        }

        private void textLogin_TextChanged(object sender, EventArgs e)
        {
            UpdateButtons();
        }

        private void textPassword_Enter(object sender, EventArgs e)
        {
            InputRules.SwitchToEnglish(sender, e);
        }

        private void textPassword_TextChanged(object sender, EventArgs e)
        {
            UpdateButtons();
        }

        private void checkShowPassword_CheckedChanged(object sender, EventArgs e)
        {
            textPassword.UseSystemPasswordChar = !checkShowPassword.Checked;
        }

        private void comboRole_SelectedIndexChanged(object sender, EventArgs e)
        {
            UpdateButtons();
        }

        private void buttonMenu_Click(object sender, EventArgs e)
        {
            Close();
        }
    }
}
