using System;
using System.Globalization;
using System.Threading;
using System.Windows.Forms;
using CourseProject_Sokolov.Forms;

namespace CourseProject_Sokolov
{
    internal static class Program
    {
        [STAThread]
        private static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            var culture = new CultureInfo("ru-RU");
            Thread.CurrentThread.CurrentCulture = culture;
            Thread.CurrentThread.CurrentUICulture = culture;
            CultureInfo.DefaultThreadCurrentCulture = culture;
            CultureInfo.DefaultThreadCurrentUICulture = culture;

            Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
            Application.ThreadException += OnThreadException;
            AppDomain.CurrentDomain.UnhandledException += OnDomainException;

            Application.Run(new FormLogin());
        }

        private static void OnThreadException(object sender, ThreadExceptionEventArgs e)
        {
            ReportFatal(e.Exception);
        }

        private static void OnDomainException(object sender, UnhandledExceptionEventArgs e)
        {
            ReportFatal(e.ExceptionObject as Exception);
        }

        private static void ReportFatal(Exception exception)
        {
            string details = exception == null ? "Неизвестная ошибка." : exception.Message;
            MessageBox.Show(
                "В работе программы произошла ошибка:\r\n\r\n" + details,
                UI.AppTheme.AppName, MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }
}
