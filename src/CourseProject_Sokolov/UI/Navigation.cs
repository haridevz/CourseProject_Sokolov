using System;
using System.Drawing;
using System.Linq;
using CourseProject_Sokolov.Services;
using System.Windows.Forms;

namespace CourseProject_Sokolov.UI
{
    internal static class Navigation
    {
        public static void FitToScreen(Form form)
        {
            Rectangle work = Screen.FromControl(form).WorkingArea;

            int width = Math.Min(form.Width, work.Width);
            int height = Math.Min(form.Height, work.Height);

            if (width != form.Width || height != form.Height)
            {
                form.MinimumSize = new Size(
                    Math.Min(form.MinimumSize.Width, width),
                    Math.Min(form.MinimumSize.Height, height));
                form.Size = new Size(width, height);
            }

            form.Location = new Point(
                work.X + (work.Width - form.Width) / 2,
                work.Y + (work.Height - form.Height) / 2);
        }

        public static DialogResult ShowModal(Form owner, Form child)
        {
            if (child == null) return DialogResult.Cancel;

            owner.Hide();
            try
            {
                return child.ShowDialog(owner);
            }
            finally
            {
                child.Dispose();
                if (Session.IsSignedIn && !owner.IsDisposed)
                {
                    owner.Show();
                    owner.Activate();
                }
            }
        }

        public static void EndSession(Form menu)
        {
            Session.SignOut();
            foreach (Form form in Application.OpenForms.Cast<Form>().Reverse().ToArray())
            {
                if (form == menu) continue;
                for (Form owner = form.Owner; owner != null; owner = owner.Owner)
                {
                    if (owner != menu) continue;
                    form.DialogResult = DialogResult.Cancel;
                    form.Hide();
                    break;
                }
            }
            menu.DialogResult = DialogResult.Cancel;
            menu.Hide();
        }

        public static bool ConfirmSignOut()
        {
            return MessageBox.Show("Выйти из учетной записи?", AppTheme.AppName,
                                   MessageBoxButtons.YesNo, MessageBoxIcon.Question)
                   == DialogResult.Yes;
        }

        public static bool ConfirmDelete(string what)
        {
            return MessageBox.Show("Удалить " + what + "?\r\nДействие нельзя отменить.",
                                   AppTheme.AppName, MessageBoxButtons.YesNo,
                                   MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2)
                   == DialogResult.Yes;
        }

        public static void Done(string message)
        {
            MessageBox.Show(message, AppTheme.AppName,
                            MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        public static void Warn(string message)
        {
            MessageBox.Show(message, AppTheme.AppName,
                            MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }

        public static void Error(string message)
        {
            MessageBox.Show(message, AppTheme.AppName,
                            MessageBoxButtons.OK, MessageBoxIcon.Error);
        }

        public static bool Ask(string question)
        {
            return MessageBox.Show(question, AppTheme.AppName,
                                   MessageBoxButtons.YesNo, MessageBoxIcon.Question)
                   == DialogResult.Yes;
        }

        public static bool BlockWindowClose(FormClosingEventArgs e, bool allowed)
        {
            if (allowed || !Session.IsSignedIn || e.CloseReason != CloseReason.UserClosing)
                return false;

            e.Cancel = true;
            return true;
        }
    }
}
