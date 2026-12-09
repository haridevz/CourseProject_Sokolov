using System;
using System.Windows.Forms;
using CourseProject_Sokolov.Services;
using CourseProject_Sokolov.UI;

namespace CourseProject_Sokolov.Forms
{
    public partial class FormMainMerchandiser : Form
    {
        private readonly IdleWatcher _idle = new IdleWatcher();
        private bool _signOutConfirmed;

        public FormMainMerchandiser()
        {
            InitializeComponent();

            AppTheme.MakePrimary(buttonProducts);
            AppTheme.MakeSecondary(buttonOrders);
            AppTheme.MakeSecondary(buttonSignOut);

            _idle.TimedOut += OnIdleTimeout;
        }

        private void FormMainMerchandiser_Load(object sender, EventArgs e)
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

        private void buttonProducts_Click(object sender, EventArgs e)
        {
            Open(new FormProducts());
        }

        private void buttonOrders_Click(object sender, EventArgs e)
        {
            Open(new FormOrders());
        }

        private void buttonSignOut_Click(object sender, EventArgs e)
        {
            if (!Navigation.ConfirmSignOut()) return;
            _signOutConfirmed = true;
            Close();
        }

        private void FormMainMerchandiser_FormClosing(object sender, FormClosingEventArgs e)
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
