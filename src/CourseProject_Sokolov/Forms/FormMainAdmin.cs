using System;
using System.Windows.Forms;
using CourseProject_Sokolov.Services;
using CourseProject_Sokolov.UI;

namespace CourseProject_Sokolov.Forms
{
    public partial class FormMainAdmin : Form
    {
        private readonly IdleWatcher _idle = new IdleWatcher();
        private bool _signOutConfirmed;

        public FormMainAdmin()
        {
            InitializeComponent();

            AppTheme.MakePrimary(buttonCategories);
            AppTheme.MakeSecondary(buttonUsers);
            AppTheme.MakeSecondary(buttonSettings);
            AppTheme.MakeSecondary(buttonSignOut);

            _idle.TimedOut += OnIdleTimeout;
        }

        private void FormMainAdmin_Load(object sender, EventArgs e)
        {
            Navigation.FitToScreen(this);
            labelUser.Text = Session.Caption;
            labelHint.Text = "Выход из программы выполняется с формы авторизации. " +
                             "При бездействии более " + _idle.TimeoutSeconds +
                             " с потребуется повторный вход.";
            _idle.Start();
        }

        private void OnIdleTimeout(object sender, EventArgs e)
        {
            _idle.Stop();
            Navigation.Warn("Сеанс завершён из-за бездействия.\r\nВойдите в систему заново.");
            _signOutConfirmed = true;
            Close();
        }

        private void Open(Form child)
        {
            _idle.Stop();
            Navigation.ShowModal(this, child);
            _idle.Reset();
            _idle.Start();
        }

        private void buttonCategories_Click(object sender, EventArgs e)
        {
            Open(new FormCategories());
        }

        private void buttonUsers_Click(object sender, EventArgs e)
        {
            Open(new FormUsers());
        }

        private void buttonSettings_Click(object sender, EventArgs e)
        {
            Open(new FormSettings());
        }

        private void buttonSignOut_Click(object sender, EventArgs e)
        {
            if (!Navigation.ConfirmSignOut()) return;
            _signOutConfirmed = true;
            Close();
        }

        private void FormMainAdmin_FormClosing(object sender, FormClosingEventArgs e)
        {
            if (Navigation.BlockWindowClose(e, _signOutConfirmed))
            {
                buttonSignOut_Click(sender, EventArgs.Empty);
                return;
            }
            _idle.Dispose();
        }
    }
}
