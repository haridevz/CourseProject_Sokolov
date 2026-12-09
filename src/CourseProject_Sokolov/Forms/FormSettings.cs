using System;
using System.IO;
using System.Windows.Forms;
using CourseProject_Sokolov.Data;
using CourseProject_Sokolov.Services;
using CourseProject_Sokolov.UI;

namespace CourseProject_Sokolov.Forms
{
    public partial class FormSettings : Form
    {
        public FormSettings()
        {
            InitializeComponent();

            AppTheme.MakePrimary(buttonBackup);
            AppTheme.MakeSecondary(buttonRestore);
            AppTheme.MakeSecondary(buttonImport);
            AppTheme.MakeSecondary(buttonExport);
            AppTheme.MakeSecondary(buttonPickFile);
            AppTheme.MakeSecondary(buttonMenu);
        }

        private void FormSettings_Load(object sender, EventArgs e)
        {
            Navigation.FitToScreen(this);
            labelUser.Text = Session.Caption;
            comboTable.Items.AddRange(LookupRepository.ExportableTables());
            comboTable.SelectedIndex = 0;
        }

        private void buttonPickFile_Click(object sender, EventArgs e)
        {
            using (var dialog = new OpenFileDialog())
            {
                dialog.Title = "Выберите CSV-файл для импорта";
                dialog.Filter = "CSV-файлы (*.csv)|*.csv|Все файлы (*.*)|*.*";
                dialog.InitialDirectory = AppPaths.Exports;
                if (dialog.ShowDialog(this) != DialogResult.OK) return;

                textFile.Text = dialog.FileName;
            }
        }

        private void buttonExport_Click(object sender, EventArgs e)
        {
            string table = Convert.ToString(comboTable.SelectedItem);

            Cursor = Cursors.WaitCursor;
            CsvResult result;
            try
            {
                result = CsvService.Export(table);
            }
            finally
            {
                Cursor = Cursors.Default;
            }

            if (!result.Success)
            {
                Navigation.Error("Не удалось экспортировать данные:\r\n" + result.Error);
                return;
            }

            textFile.Text = result.FilePath;
            Navigation.Done("Данные таблицы «" + table + "» экспортированы.\r\n" +
                            "Строк: " + result.RowCount + "\r\nФайл: " + result.FilePath);
        }

        private void buttonImport_Click(object sender, EventArgs e)
        {
            string table = Convert.ToString(comboTable.SelectedItem);
            string file = textFile.Text.Trim();

            if (file.Length == 0 || !File.Exists(file))
            {
                Navigation.Warn("Сначала выберите CSV-файл для импорта.");
                return;
            }
            if (!Navigation.Ask("Импортировать данные из файла\r\n" + Path.GetFileName(file) +
                                "\r\nв таблицу «" + table + "»?\r\n\r\n" +
                                "Записи с совпадающим ключом будут заменены."))
                return;

            Cursor = Cursors.WaitCursor;
            CsvResult result;
            try
            {
                result = CsvService.Import(table, file);
            }
            finally
            {
                Cursor = Cursors.Default;
            }

            if (!result.Success)
            {
                Navigation.Error("Не удалось импортировать данные:\r\n" + result.Error +
                                 "\r\n\r\nБаза данных не изменена.");
                return;
            }

            Navigation.Done("Импорт завершён.\r\nОбработано строк: " + result.RowCount);
        }

        private void buttonBackup_Click(object sender, EventArgs e)
        {
            Cursor = Cursors.WaitCursor;
            BackupResult result;
            try
            {
                result = BackupService.Backup();
            }
            finally
            {
                Cursor = Cursors.Default;
            }

            if (!result.Success)
            {
                Navigation.Error("Не удалось создать резервную копию:\r\n" + result.Error);
                return;
            }

            long size = new FileInfo(result.FilePath).Length;
            Navigation.Done("Резервная копия создана.\r\nРазмер: " + (size / 1024) +
                            " КБ\r\nФайл: " + result.FilePath);
        }

        private void buttonRestore_Click(object sender, EventArgs e)
        {
            string file;
            using (var dialog = new OpenFileDialog())
            {
                dialog.Title = "Выберите файл дампа для восстановления";
                dialog.Filter = "Дампы SQL (*.sql)|*.sql|Все файлы (*.*)|*.*";
                dialog.InitialDirectory = AppPaths.Backups;
                if (dialog.ShowDialog(this) != DialogResult.OK) return;
                file = dialog.FileName;
            }

            if (!Navigation.Ask("Восстановить базу данных из файла\r\n" +
                                Path.GetFileName(file) + "?\r\n\r\n" +
                                "ВНИМАНИЕ: текущие данные будут заменены."))
                return;
            if (!Navigation.Ask("Точно восстановить? Отменить это действие нельзя."))
                return;

            Cursor = Cursors.WaitCursor;
            BackupResult result;
            try
            {
                result = BackupService.Restore(file);
            }
            finally
            {
                Cursor = Cursors.Default;
            }

            if (!result.Success)
            {
                Navigation.Error("Не удалось восстановить базу данных:\r\n" + result.Error);
                return;
            }

            Navigation.Done("База данных восстановлена из дампа.\r\n" +
                            "Изменения вступят в силу при следующем открытии форм.");
        }

        private void buttonMenu_Click(object sender, EventArgs e)
        {
            Close();
        }
    }
}
