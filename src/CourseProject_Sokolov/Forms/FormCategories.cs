using System;
using System.Data;
using System.Windows.Forms;
using CourseProject_Sokolov.Data;
using CourseProject_Sokolov.Services;
using CourseProject_Sokolov.UI;

namespace CourseProject_Sokolov.Forms
{
    public partial class FormCategories : Form
    {
        private DataTable _categories;
        private int _selectedId;
        private string _selectedName = string.Empty;

        public FormCategories()
        {
            InitializeComponent();

            AppTheme.MakePrimary(buttonAdd);
            AppTheme.MakeSecondary(buttonEdit);
            AppTheme.MakeSecondary(buttonDelete);
            AppTheme.MakeSecondary(buttonClear);
            AppTheme.MakeSecondary(buttonMenu);
            AppTheme.StyleGrid(gridCategories);
        }

        private void FormCategories_Load(object sender, EventArgs e)
        {
            Navigation.FitToScreen(this);
            labelUser.Text = Session.Caption;
            LoadData();
        }

        private void LoadData()
        {
            _categories = CategoryRepository.GetAll();
            gridCategories.DataSource = _categories;
            ConfigureColumns();

            labelCount.Text = "Записей в базе данных: " + _categories.Rows.Count;
            ClearSelection();
        }

        private void ConfigureColumns()
        {
            if (gridCategories.Columns.Count == 0) return;

            gridCategories.Columns["category_id"].HeaderText = "Код";
            gridCategories.Columns["category_id"].Width = 70;
            gridCategories.Columns["name"].HeaderText = "Наименование категории";
            gridCategories.Columns["name"].AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill;
            gridCategories.Columns["products_count"].HeaderText = "Товаров";
            gridCategories.Columns["products_count"].Width = 110;
        }

        private void gridCategories_SelectionChanged(object sender, EventArgs e)
        {
            if (gridCategories.CurrentRow == null || gridCategories.CurrentRow.IsNewRow)
            {
                ClearSelection();
                return;
            }

            DataRowView row = gridCategories.CurrentRow.DataBoundItem as DataRowView;
            if (row == null) return;

            _selectedId = Convert.ToInt32(row["category_id"]);
            _selectedName = Convert.ToString(row["name"]);
            textName.Text = _selectedName;

            UpdateButtons();
        }

        private void ClearSelection()
        {
            _selectedId = 0;
            _selectedName = string.Empty;
            textName.Clear();
            UpdateButtons();
        }

        private void UpdateButtons()
        {
            string current = InputRules.Normalize(textName.Text);

            buttonAdd.Enabled = current.Length > 0;
            buttonDelete.Enabled = _selectedId > 0;
            buttonEdit.Enabled = _selectedId > 0 && current.Length > 0 && current != _selectedName;
        }

        private void buttonAdd_Click(object sender, EventArgs e)
        {
            string name = InputRules.Normalize(textName.Text);
            if (!ValidateName(name, 0)) return;

            CategoryRepository.Insert(name);
            LoadData();
            Navigation.Done("Категория «" + name + "» добавлена.");
        }

        private void buttonEdit_Click(object sender, EventArgs e)
        {
            string name = InputRules.Normalize(textName.Text);
            if (!ValidateName(name, _selectedId)) return;

            CategoryRepository.Update(_selectedId, name);
            LoadData();
            Navigation.Done("Категория переименована в «" + name + "».");
        }

        private void buttonDelete_Click(object sender, EventArgs e)
        {
            if (_selectedId == 0) return;

            if (CategoryRepository.HasProducts(_selectedId))
            {
                Navigation.Warn("Категорию «" + _selectedName + "» удалить нельзя: " +
                                "на неё ссылаются товары.\r\n" +
                                "Сначала измените категорию у этих товаров.");
                return;
            }

            if (!Navigation.ConfirmDelete("категорию «" + _selectedName + "»")) return;

            CategoryRepository.Delete(_selectedId);
            LoadData();
            Navigation.Done("Категория удалена.");
        }

        private void buttonClear_Click(object sender, EventArgs e)
        {
            gridCategories.ClearSelection();
            ClearSelection();
            textName.Focus();
        }

        private bool ValidateName(string name, int exceptId)
        {
            if (name.Length < 3)
            {
                Navigation.Warn("Наименование категории должно содержать не менее 3 символов.");
                return false;
            }
            if (CategoryRepository.NameExists(name, exceptId))
            {
                Navigation.Warn("Категория «" + name + "» уже есть в справочнике.");
                return false;
            }
            return true;
        }

        private void textName_Enter(object sender, EventArgs e)
        {
            InputRules.SwitchToRussian(sender, e);
        }

        private void textName_KeyPress(object sender, KeyPressEventArgs e)
        {
            InputRules.FullNameKeyPress(sender, e);
        }

        private void textName_TextChanged(object sender, EventArgs e)
        {
            InputRules.CapitalizeFirst(sender, e);
            UpdateButtons();
        }

        private void buttonMenu_Click(object sender, EventArgs e)
        {
            Close();
        }

        private void FormCategories_FormClosing(object sender, FormClosingEventArgs e)
        {
        }
    }
}
