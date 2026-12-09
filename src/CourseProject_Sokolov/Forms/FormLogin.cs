using System;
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
            textLogin.Focus();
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
            textLogin.Focus();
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
            buttonLogin.Enabled = availability == DatabaseAvailability.Ready;
            labelStatus.Text = availability == DatabaseAvailability.Ready ? string.Empty : error;
            return availability;
        }

        private void buttonLogin_Click(object sender, EventArgs e)
        {
            labelStatus.Text = string.Empty;

            string login = textLogin.Text.Trim();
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
                labelStatus.Text = "Заполните логин и пароль.";
                return false;
            }
            if (login.Length < AuthService.MinLoginLength)
            {
                labelStatus.Text = "Логин должен содержать не менее " +
                                   AuthService.MinLoginLength + " символов.";
                return false;
            }
            if (password.Length < AuthService.MinPasswordLength)
            {
                labelStatus.Text = "Пароль должен содержать не менее " +
                                   AuthService.MinPasswordLength + " символов.";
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

            Hide();
            menu.ShowDialog(this);
            menu.Dispose();

            Session.SignOut();
            ResetForm();
            Show();
        }

        private void ResetForm()
        {
            _auth.Reset();
            ShowCaptcha(false);
            textLogin.Clear();
            textPassword.Clear();
            checkShowPassword.Checked = false;
            labelStatus.Text = string.Empty;
            textLogin.Focus();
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
            _lockSecondsLeft = seconds;
            SetFormEnabled(false);
            UpdateLockLabel();
            timerLock.Start();
        }

        private void timerLock_Tick(object sender, EventArgs e)
        {
            _lockSecondsLeft--;
            if (_lockSecondsLeft > 0)
            {
                UpdateLockLabel();
                return;
            }

            timerLock.Stop();
            labelLock.Text = string.Empty;
            SetFormEnabled(true);
            labelStatus.Text = "Блокировка снята, попробуйте войти ещё раз.";
            textLogin.Focus();
        }

        private void UpdateLockLabel()
        {
            labelLock.Text = "Вход заблокирован: " + _lockSecondsLeft + " с";
        }

        private void SetFormEnabled(bool enabled)
        {
            textLogin.Enabled = enabled;
            textPassword.Enabled = enabled;
            checkShowPassword.Enabled = enabled;
            panelCaptcha.Enabled = enabled;
            buttonLogin.Enabled = enabled;
        }

        private void textLogin_Enter(object sender, EventArgs e)
        {
            InputRules.SwitchToEnglish(sender, e);
        }

        private void textLogin_KeyPress(object sender, KeyPressEventArgs e)
        {
            InputRules.LoginKeyPress(sender, e);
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
