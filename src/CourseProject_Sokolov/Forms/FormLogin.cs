using System;
using System.Data;
using System.Diagnostics;
using System.Windows.Forms;
using CourseProject_Sokolov.Data;
using CourseProject_Sokolov.Services;
using CourseProject_Sokolov.UI;

namespace CourseProject_Sokolov.Forms
{
    public partial class FormLogin : Form
    {
        private readonly AuthService _auth = new AuthService();
        private readonly CaptchaService _captcha = new CaptchaService();

        private int _lockSecondsLeft;
        private readonly Stopwatch _lockClock = new Stopwatch();
        private int _lockDuration;
        private bool _accountsAvailable;
        private bool _exitConfirmed;
        private readonly Button _buttonDbSettings;

        public FormLogin()
        {
            InitializeComponent();

            AppTheme.MakePrimary(buttonLogin);
            AppTheme.MakeSecondary(buttonExit);
            AppTheme.MakeSecondary(buttonRefreshCaptcha);

            _buttonDbSettings = new Button
            {
                Text = "Настройка подключения к БД",
                Anchor = AnchorStyles.Bottom | AnchorStyles.Left,
                Location = new System.Drawing.Point(28, 30),
                Size = new System.Drawing.Size(200, 26),
                Font = new System.Drawing.Font("Segoe UI", 8.5F)
            };
            AppTheme.MakeSecondary(_buttonDbSettings);
            _buttonDbSettings.Click += ButtonDbSettings_Click;
            panelFooter.Controls.Add(_buttonDbSettings);
            Shown += FormLogin_Shown;
        }

        private void FormLogin_Load(object sender, EventArgs e)
        {
            Navigation.FitToScreen(this);
            comboLogin.Focus();
        }

        private void FormLogin_Shown(object sender, EventArgs e)
        {
            string error;
            DatabaseAvailability availability = RefreshConnectionStatus(out error);
            while (availability != DatabaseAvailability.Ready)
            {
                bool initialize = availability == DatabaseAvailability.NeedsSetup;
                string message = initialize
                    ? error + "\r\n\r\nСоздать базу и заполнить её стандартными данными?"
                    : "Не удалось подключиться к серверу базы данных:\r\n" + error +
                      "\r\n\r\nИзменить параметры подключения?";
                if (MessageBox.Show(this, message,
                        AppTheme.AppName, MessageBoxButtons.YesNo, MessageBoxIcon.Warning)
                    != DialogResult.Yes)
                    break;

                using (var form = new FormDbConnection(initialize))
                {
                    if (form.ShowDialog(this) != DialogResult.OK)
                        break;
                }
                availability = RefreshConnectionStatus(out error);
            }
            comboLogin.Focus();
        }

        private void ButtonDbSettings_Click(object sender, EventArgs e)
        {
            using (var form = new FormDbConnection())
            {
                form.ShowDialog(this);
            }
            RefreshConnectionStatus();
        }

        private void RefreshConnectionStatus()
        {
            string error;
            RefreshConnectionStatus(out error);
        }

        private DatabaseAvailability RefreshConnectionStatus(out string error)
        {
            DatabaseAvailability availability = Db.CheckAvailability(out error);
            comboLogin.DataSource = null;
            if (availability == DatabaseAvailability.Ready)
            {
                try
                {
                    var accounts = AuthService.GetLoginOptions();
                    accounts.Columns.Add("display_name", typeof(string), "full_name + ' — ' + login");
                    comboLogin.DisplayMember = "display_name";
                    comboLogin.ValueMember = "login";
                    comboLogin.DataSource = accounts;
                    int dropDownWidth = comboLogin.Width;
                    foreach (DataRow account in accounts.Rows)
                    {
                        int textWidth = TextRenderer.MeasureText(Convert.ToString(account["display_name"]), comboLogin.Font).Width;
                        dropDownWidth = Math.Max(dropDownWidth, textWidth + SystemInformation.VerticalScrollBarWidth);
                    }
                    comboLogin.DropDownWidth = Math.Min(dropDownWidth, Screen.FromControl(comboLogin).WorkingArea.Width);
                    comboLogin.SelectedIndex = -1;
                }
                catch (Exception ex)
                {
                    error = "Не удалось загрузить список пользователей. " + ex.Message;
                    availability = DatabaseAvailability.Unavailable;
                }
            }
            _accountsAvailable = availability == DatabaseAvailability.Ready && comboLogin.Items.Count > 0;
            comboLogin.Enabled = _accountsAvailable && _lockSecondsLeft == 0;
            buttonLogin.Enabled = comboLogin.Enabled;
            labelStatus.Text = availability == DatabaseAvailability.Ready
                ? (_accountsAvailable ? string.Empty : "В базе нет доступных учётных записей.")
                : error;
            return availability;
        }

        private void buttonLogin_Click(object sender, EventArgs e)
        {
            labelStatus.Text = string.Empty;

            string login = Convert.ToString(comboLogin.SelectedValue);
            string password = textPassword.Text;

            if (!ValidateFields(login, password))
                return;

            LoginResult result = _auth.SignIn(login, password,
                                              textCaptcha.Text.Trim(), _captcha.Code);

            switch (result.Outcome)
            {
                case LoginOutcome.Success:
                    Session.SignIn(result.User);
                    OpenMainMenu();
                    break;

                case LoginOutcome.WrongCredentials:
                    labelStatus.Text = result.Message;
                    ShowCaptcha(true);
                    textPassword.Clear();
                    textPassword.Focus();
                    break;

                case LoginOutcome.WrongCaptcha:
                    labelStatus.Text = result.Message;
                    ShowCaptcha(false);
                    textPassword.Clear();
                    StartLock(result.LockSeconds);
                    break;
            }
        }

        private bool ValidateFields(string login, string password)
        {
            if (login.Length == 0 || password.Length == 0)
            {
                labelStatus.Text = "Выберите учётную запись и введите пароль.";
                return false;
            }
            if (_auth.CaptchaRequired && textCaptcha.Text.Trim().Length == 0)
            {
                labelStatus.Text = "Введите проверочный код с картинки.";
                return false;
            }
            return true;
        }

        private void OpenMainMenu()
        {
            Form menu = MainMenuFactory.ForCurrentUser();
            if (menu == null)
            {
                labelStatus.Text = "Для роли «" + Session.User.RoleName +
                                   "» не предусмотрено главное меню.";
                Session.SignOut();
                return;
            }

            bool expired = false;
            using (menu)
            using (var idle = new IdleWatcher())
            {
                idle.TimedOut += (sender, e) =>
                {
                    expired = true;
                    Navigation.EndSession(menu);
                };
                Hide();
                try
                {
                    idle.Start();
                    menu.ShowDialog(this);
                }
                finally
                {
                    Session.SignOut();
                    ResetForm();
                    RefreshConnectionStatus();
                    if (expired)
                        labelStatus.Text = "Сеанс завершён из-за бездействия. Войдите в систему заново.";
                    Show();
                }
            }
        }

        private void ResetForm()
        {
            _auth.Reset();
            ShowCaptcha(false);
            comboLogin.SelectedIndex = -1;
            textPassword.Clear();
            checkShowPassword.Checked = false;
            labelStatus.Text = string.Empty;
            comboLogin.Focus();
        }

        private void ShowCaptcha(bool visible)
        {
            panelCaptcha.Visible = visible;
            textCaptcha.Clear();

            if (visible)
                pictureCaptcha.Image = _captcha.Generate();
        }

        private void buttonRefreshCaptcha_Click(object sender, EventArgs e)
        {
            pictureCaptcha.Image = _captcha.Generate();
            textCaptcha.Clear();
            textCaptcha.Focus();
        }

        private void StartLock(int seconds)
        {
            _lockSecondsLeft = _lockDuration = seconds;
            _lockClock.Restart();
            SetFormEnabled(false);
            UpdateLockLabel();
            timerLock.Start();
        }

        private void timerLock_Tick(object sender, EventArgs e)
        {
            _lockSecondsLeft = Math.Max(0, _lockDuration - (int)_lockClock.Elapsed.TotalSeconds);
            if (_lockSecondsLeft > 0)
            {
                UpdateLockLabel();
                return;
            }

            timerLock.Stop();
            _lockClock.Stop();
            labelLock.Text = string.Empty;
            SetFormEnabled(true);
            labelStatus.Text = "Блокировка снята, попробуйте войти ещё раз.";
            comboLogin.Focus();
        }

        private void UpdateLockLabel()
        {
            labelLock.Text = "Вход заблокирован: " + _lockSecondsLeft + " с";
        }

        private void SetFormEnabled(bool enabled)
        {
            comboLogin.Enabled = enabled && _accountsAvailable;
            textPassword.Enabled = enabled;
            checkShowPassword.Enabled = enabled;
            panelCaptcha.Enabled = enabled;
            buttonLogin.Enabled = enabled && _accountsAvailable;
        }

        private void textPassword_Enter(object sender, EventArgs e)
        {
            InputRules.SwitchToEnglish(sender, e);
        }

        private void textCaptcha_Enter(object sender, EventArgs e)
        {
            InputRules.SwitchToEnglish(sender, e);
        }

        private void checkShowPassword_CheckedChanged(object sender, EventArgs e)
        {
            textPassword.UseSystemPasswordChar = !checkShowPassword.Checked;
        }

        private void buttonExit_Click(object sender, EventArgs e)
        {
            if (MessageBox.Show("Завершить работу с программой?", AppTheme.AppName,
                                MessageBoxButtons.YesNo, MessageBoxIcon.Question)
                != DialogResult.Yes)
                return;

            _exitConfirmed = true;
            Close();
        }

        private void FormLogin_FormClosing(object sender, FormClosingEventArgs e)
        {
            if (_exitConfirmed || e.CloseReason != CloseReason.UserClosing)
            {
                BackupService.RunAutomaticBackup();
                _captcha.Dispose();
                return;
            }

            e.Cancel = true;
            buttonExit_Click(sender, EventArgs.Empty);
        }
    }
}
