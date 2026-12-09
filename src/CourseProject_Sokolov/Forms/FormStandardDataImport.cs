using System;
using System.Drawing;
using System.Windows.Forms;
using CourseProject_Sokolov.Services;
using CourseProject_Sokolov.UI;

namespace CourseProject_Sokolov.Forms
{
    internal sealed class FormStandardDataImport : Form
    {
        private readonly TextBox _password = new TextBox { UseSystemPasswordChar = true };
        private readonly TextBox _confirmation = new TextBox { UseSystemPasswordChar = true };
        private readonly Label _status = new Label { AutoSize = true, ForeColor = AppTheme.Muted };

        public FormStandardDataImport(ConnectionSettingsData settings)
        {
            Text = "Импорт стандартных данных";
            Font = new Font("Segoe UI", 9.75F);
            BackColor = Color.White;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            StartPosition = FormStartPosition.CenterParent;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;
            ClientSize = new Size(490, 260);

            var layout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(18),
                ColumnCount = 2,
                RowCount = 5
            };
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 164));
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 34));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 34));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 30));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 40));

            var description = new Label
            {
                Dock = DockStyle.Fill,
                Text = "База «" + settings.Database + "» на " + settings.Server + ":" + settings.Port + ".\r\n" +
                       "Стандартные данные заменят содержимое таблиц приложения.\r\n" +
                       "Оставьте поля пустыми для стандартного пароля " + StandardDataImport.AdminLogin + "."
            };
            layout.Controls.Add(description, 0, 0);
            layout.SetColumnSpan(description, 2);

            layout.Controls.Add(new Label { Text = "Свой пароль", AutoSize = true }, 0, 1);
            _password.Dock = DockStyle.Top;
            _password.MaxLength = AuthService.MaxPasswordLength;
            layout.Controls.Add(_password, 1, 1);
            layout.Controls.Add(new Label { Text = "Повторите пароль", AutoSize = true }, 0, 2);
            _confirmation.Dock = DockStyle.Top;
            _confirmation.MaxLength = AuthService.MaxPasswordLength;
            layout.Controls.Add(_confirmation, 1, 2);
            _status.Text = "Свой пароль: от " + AuthService.MinPasswordLength + " до " + AuthService.MaxPasswordLength + " символов.";
            layout.Controls.Add(_status, 0, 3);
            layout.SetColumnSpan(_status, 2);

            var accept = new Button { Text = "Импортировать", AutoSize = true, Height = 34 };
            var cancel = new Button { Text = "Отмена", AutoSize = true, Height = 34, DialogResult = DialogResult.Cancel };
            AppTheme.MakePrimary(accept);
            AppTheme.MakeSecondary(cancel);
            accept.Click += ConfirmImport;
            var actions = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.RightToLeft };
            actions.Controls.Add(cancel);
            actions.Controls.Add(accept);
            layout.Controls.Add(actions, 0, 4);
            layout.SetColumnSpan(actions, 2);

            Controls.Add(layout);
            AcceptButton = accept;
            CancelButton = cancel;
            Shown += (sender, e) => _password.Focus();
        }

        public string AdminPassword { get { return _password.Text; } }

        private void ConfirmImport(object sender, EventArgs e)
        {
            if (_password.Text.Length == 0 && _confirmation.Text.Length == 0)
            {
                DialogResult = DialogResult.OK;
                return;
            }
            if (_password.Text.Length < AuthService.MinPasswordLength)
            {
                _status.ForeColor = AppTheme.Danger;
                _status.Text = "Пароль должен содержать минимум " + AuthService.MinPasswordLength + " символов.";
                _password.Focus();
                return;
            }
            if (_password.Text != _confirmation.Text)
            {
                _status.ForeColor = AppTheme.Danger;
                _status.Text = "Пароли не совпадают.";
                _confirmation.Focus();
                return;
            }
            DialogResult = DialogResult.OK;
        }
    }
}
