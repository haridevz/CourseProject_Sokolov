using System;
using System.Drawing;
using System.IO;
using System.Threading.Tasks;
using System.Windows.Forms;
using CourseProject_Sokolov.Services;
using CourseProject_Sokolov.UI;

namespace CourseProject_Sokolov.Forms
{
    public partial class FormDbConnection : Form
    {
        private bool _importInProgress;
        private readonly bool _initializeOnOpen;

        public FormDbConnection() : this(false)
        {
        }

        internal FormDbConnection(bool initializeOnOpen)
        {
            _initializeOnOpen = initializeOnOpen;
            InitializeComponent();

            AppTheme.MakePrimary(buttonSave);
            AppTheme.MakeSecondary(buttonTest);
            AppTheme.MakeSecondary(buttonReset);
            AppTheme.MakeSecondary(buttonCancel);
            AppTheme.MakeSecondary(buttonBrowse);
            AppTheme.MakeSecondary(buttonImportStandardData);
            Text = "Подключение к базе данных — " + AppTheme.AppName;
            if (_initializeOnOpen)
                Shown += (sender, e) => buttonImportStandardData.PerformClick();
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            base.OnFormClosing(e);
            if (_importInProgress && e.CloseReason == CloseReason.UserClosing)
                e.Cancel = true;
        }

        private void FormDbConnection_Load(object sender, EventArgs e)
        {
            LoadCurrent();
            textServer.Focus();
        }

        private void LoadCurrent()
        {
            ConnectionSettingsData data = ConnectionSettings.Load();
            textServer.Text = data.Server;
            textPort.Text = data.Port;
            textDatabase.Text = data.Database;
            textUser.Text = data.User;
            textPassword.Text = data.Password;
            textMySqlBinDir.Text = data.MySqlBinDir;

            ShowInfo(ConnectionSettings.HasOverride
                ? "Используются параметры, сохранённые в этом окне."
                : "Используются параметры по умолчанию из файла настроек программы.");
        }

        private ConnectionSettingsData ReadForm()
        {
            return new ConnectionSettingsData
            {
                Server = textServer.Text.Trim(),
                Port = textPort.Text.Trim(),
                Database = textDatabase.Text.Trim(),
                User = textUser.Text.Trim(),
                Password = textPassword.Text,
                MySqlBinDir = textMySqlBinDir.Text.Trim()
            };
        }

        private bool ValidateData(ConnectionSettingsData data)
        {
            if (data.Server.Length == 0 || data.Database.Length == 0 || data.User.Length == 0)
            {
                ShowError("Заполните сервер, базу данных и пользователя.");
                return false;
            }
            ushort port;
            if (!ushort.TryParse(data.Port, out port) || port == 0)
            {
                ShowError("Порт должен быть числом от 1 до 65535.");
                textPort.Focus();
                return false;
            }
            return true;
        }

        private bool TryConnect(ConnectionSettingsData data, out string error)
        {
            Cursor = Cursors.WaitCursor;
            try
            {
                using (var connection = new MySqlConnector.MySqlConnection(
                           ConnectionSettings.BuildConnectionString(data)))
                {
                    connection.Open();
                }
                error = null;
                return true;
            }
            catch (Exception ex)
            {
                error = ex.Message;
                return false;
            }
            finally
            {
                Cursor = Cursors.Default;
            }
        }

        private void ShowInfo(string message)
        {
            labelStatus.ForeColor = AppTheme.Muted;
            labelStatus.Text = message;
        }

        private void ShowError(string message)
        {
            labelStatus.ForeColor = AppTheme.Danger;
            labelStatus.Text = message;
        }

        private void ShowOk(string message)
        {
            labelStatus.ForeColor = Color.FromArgb(30, 130, 60);
            labelStatus.Text = message;
        }

        private void textPort_KeyPress(object sender, KeyPressEventArgs e)
        {
            if (!char.IsDigit(e.KeyChar) && !char.IsControl(e.KeyChar))
                e.Handled = true;
        }

        private void buttonBrowse_Click(object sender, EventArgs e)
        {
            using (var dialog = new FolderBrowserDialog())
            {
                dialog.Description = "Папка с mysql.exe и mysqldump.exe";
                if (Directory.Exists(textMySqlBinDir.Text))
                    dialog.SelectedPath = textMySqlBinDir.Text;

                if (dialog.ShowDialog(this) == DialogResult.OK)
                    textMySqlBinDir.Text = dialog.SelectedPath;
            }
        }

        private void buttonTest_Click(object sender, EventArgs e)
        {
            ConnectionSettingsData data = ReadForm();
            if (!ValidateData(data)) return;

            buttonTest.Enabled = false;
            string error;
            if (TryConnect(data, out error))
                ShowOk("Подключение установлено успешно.");
            else
                ShowError("Не удалось подключиться:\r\n" + error);
            buttonTest.Enabled = true;
        }

        private void buttonSave_Click(object sender, EventArgs e)
        {
            ConnectionSettingsData data = ReadForm();
            if (!ValidateData(data)) return;

            string error;
            if (!TryConnect(data, out error))
            {
                ShowError("Не удалось подключиться:\r\n" + error);
                if (MessageBox.Show(this,
                        "Подключиться с этими параметрами не удалось.\r\nВсё равно сохранить их?",
                        AppTheme.AppName, MessageBoxButtons.YesNo, MessageBoxIcon.Warning)
                    != DialogResult.Yes)
                    return;
            }

            SaveConnection(data);
        }

        private async void buttonImportStandardData_Click(object sender, EventArgs e)
        {
            ConnectionSettingsData data = ReadForm();
            if (!ValidateData(data)) return;

            string password;
            using (var confirmation = new FormStandardDataImport(data))
            {
                if (confirmation.ShowDialog(this) != DialogResult.OK)
                    return;
                password = confirmation.AdminPassword;
            }

            _importInProgress = true;
            panelBody.Enabled = panelFooter.Enabled = false;
            Cursor = Cursors.WaitCursor;
            ShowInfo("Импорт стандартных данных…");
            bool imported = false;
            try
            {
                await Task.Run(() => StandardDataImport.Import(data, password));
                imported = true;
                ShowOk("Данные импортированы. Нажмите «Сохранить», чтобы подключить эту базу.\r\n" +
                       "Для входа используйте " + StandardDataImport.AdminLogin +
                       (string.IsNullOrEmpty(password) ? " и пароль из Пароли.md." : " и заданный пароль."));
            }
            catch (Exception ex)
            {
                ShowError("Не удалось импортировать стандартные данные:\r\n" + ex.Message);
            }
            finally
            {
                _importInProgress = false;
                panelBody.Enabled = panelFooter.Enabled = true;
                Cursor = Cursors.Default;
            }
            if (imported && _initializeOnOpen)
                SaveConnection(data);
        }

        private void SaveConnection(ConnectionSettingsData data)
        {
            try
            {
                ConnectionSettings.Save(data);
            }
            catch (Exception ex)
            {
                ShowError("Не удалось сохранить параметры:\r\n" + ex.Message);
                return;
            }

            DialogResult = DialogResult.OK;
            Close();
        }

        private void buttonReset_Click(object sender, EventArgs e)
        {
            if (MessageBox.Show(this,
                    "Вернуть параметры подключения по умолчанию (из файла настроек программы)?",
                    AppTheme.AppName, MessageBoxButtons.YesNo, MessageBoxIcon.Question)
                != DialogResult.Yes)
                return;

            ConnectionSettings.ResetToDefault();
            LoadCurrent();
        }
    }
}
