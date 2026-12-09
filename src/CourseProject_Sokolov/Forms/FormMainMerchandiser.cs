using System;
using System.Windows.Forms;
using CourseProject_Sokolov.Services;
using CourseProject_Sokolov.UI;

namespace CourseProject_Sokolov.Forms
{
    public partial class FormMainMerchandiser : Form
    {
        private bool _signOutConfirmed;

        public FormMainMerchandiser()
        {
            InitializeComponent();

            AppTheme.MakePrimary(buttonProducts);
            AppTheme.MakeSecondary(buttonOrders);
            AppTheme.MakeSecondary(buttonSignOut);
            AppTheme.InsertMenuButton(tableButtons, buttonSignOut, "Карточки товаров",
                (sender, e) => Open(new FormProductCatalog()));
            AppTheme.InsertMenuButton(tableButtons, buttonSignOut, "Списание товаров",
                (sender, e) => Open(new FormStockWriteOff()));

        }

        private void FormMainMerchandiser_Load(object sender, EventArgs e)
        {
            Navigation.FitToScreen(this);
            labelUser.Text = Session.Caption;
            labelHint.Text = "Выход из программы выполняется с формы авторизации. " +
                             "При бездействии более " + IdleWatcher.ReadConfiguredTimeout() +
                             " с потребуется повторный вход.";
        }

        private void Open(Form child)
        {
            Navigation.ShowModal(this, child);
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
        }
    }
}
