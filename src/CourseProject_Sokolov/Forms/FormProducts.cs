using System;
using System.Data;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Windows.Forms;
using CourseProject_Sokolov.Data;
using CourseProject_Sokolov.Services;
using CourseProject_Sokolov.UI;

namespace CourseProject_Sokolov.Forms
{
    public partial class FormProducts : Form
    {
        private DataTable _products;
        private DataView _view;
        private Paginator _pager;

        private string _selectedArticle = string.Empty;
        private byte[] _photo;
        private bool _photoChanged;
        private bool _loading;

        public FormProducts()
        {
            InitializeComponent();

            AppTheme.MakePrimary(buttonAdd);
            AppTheme.MakeSecondary(buttonEdit);
            AppTheme.MakeSecondary(buttonDelete);
            AppTheme.MakeSecondary(buttonClear);
            AppTheme.MakeSecondary(buttonPhotoSet);
            AppTheme.MakeSecondary(buttonPhotoDelete);
            AppTheme.MakeSecondary(buttonResetFilter);
            AppTheme.MakeSecondary(buttonPrevious);
            AppTheme.MakeSecondary(buttonNext);
            AppTheme.MakeSecondary(buttonMenu);
            AppTheme.StyleGrid(gridProducts);
        }

        private void FormProducts_Load(object sender, EventArgs e)
        {
            Navigation.FitToScreen(this);
            labelUser.Text = Session.Caption;
            ApplyRolePermissions();

            DataTable categories = LookupRepository.Categories();
            comboCategory.DisplayMember = "name";
            comboCategory.ValueMember = "category_id";
            comboCategory.DataSource = categories;

            DataTable filter = categories.Copy();
            DataRow all = filter.NewRow();
            all["category_id"] = 0;
            all["name"] = "— все категории —";
            filter.Rows.InsertAt(all, 0);
            comboFilterCategory.DisplayMember = "name";
            comboFilterCategory.ValueMember = "category_id";
            comboFilterCategory.DataSource = filter;

            comboSort.SelectedIndex = 0;
            LoadData();
        }

        private void ApplyRolePermissions()
        {
            bool canEdit = Session.CanEditProducts;

            buttonAdd.Visible = canEdit;
            buttonEdit.Visible = canEdit;
            buttonDelete.Visible = canEdit;
            buttonClear.Visible = canEdit;
            buttonPhotoSet.Visible = canEdit;
            buttonPhotoDelete.Visible = canEdit;

            textArticle.ReadOnly = !canEdit;
            textName.ReadOnly = !canEdit;
            textQuantity.ReadOnly = !canEdit;
            textPrice.ReadOnly = !canEdit;
            textDescription.ReadOnly = !canEdit;
            comboCategory.Enabled = canEdit;

            if (!canEdit)
            {
                Text = "Просмотр товаров — Сувенирная лавка";
                labelTitle.Text = "Просмотр товаров";
                labelSubtitle.Text = "Каталог для оформления заказа";
            }
        }

        private void LoadData()
        {
            _loading = true;

            _products = ProductRepository.GetAll();
            _view = new DataView(_products);
            _pager = new Paginator(_view);

            _loading = false;

            ApplyFilters();
            ClearSelection();
        }

        private void ApplyFilters(bool resetPage = true)
        {
            if (_loading || _view == null) return;

            string search = InputRules.Normalize(textSearch.Text).Replace("'", "''");
            int categoryId = comboFilterCategory.SelectedValue == null
                ? 0 : Convert.ToInt32(comboFilterCategory.SelectedValue);

            string filter = string.Empty;
            if (search.Length > 0)
                filter = "name LIKE '%" + search + "%'";
            if (categoryId > 0)
                filter += (filter.Length > 0 ? " AND " : string.Empty) +
                          "category_id = " + categoryId;

            _view.RowFilter = filter;
            _view.Sort = CurrentSort();

            if (resetPage) _pager.First();
            ShowPage();
        }

        private string CurrentSort()
        {
            switch (comboSort.SelectedIndex)
            {
                case 1: return "price ASC";
                case 2: return "price DESC";
                case 3: return "quantity DESC";
                default: return "article ASC";
            }
        }

        private void ShowPage()
        {
            gridProducts.DataSource = _pager.CurrentPage();
            ConfigureColumns();

            labelPage.Text = _pager.Describe();
            _pager.BindButtons(buttonPrevious, buttonNext);
            labelCount.Text = "Записей в базе данных: " + _pager.TotalCount +
                              " · отобрано: " + _pager.FilteredCount;
        }

        private void ConfigureColumns()
        {
            if (gridProducts.Columns.Count == 0) return;

            gridProducts.Columns["article"].HeaderText = "Артикул";
            gridProducts.Columns["article"].Width = 100;
            gridProducts.Columns["name"].HeaderText = "Наименование";
            gridProducts.Columns["name"].AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill;
            gridProducts.Columns["category"].HeaderText = "Категория";
            gridProducts.Columns["category"].Width = 120;
            gridProducts.Columns["quantity"].HeaderText = "Остаток";
            gridProducts.Columns["quantity"].Width = 80;
            gridProducts.Columns["price"].HeaderText = "Цена, руб.";
            gridProducts.Columns["price"].Width = 100;
            gridProducts.Columns["price"].DefaultCellStyle.Format = "N2";
            gridProducts.Columns["price"].DefaultCellStyle.Alignment =
                DataGridViewContentAlignment.MiddleRight;
            gridProducts.Columns["category_id"].Visible = false;
            gridProducts.Columns["description"].Visible = false;
            gridProducts.Columns["has_photo"].Visible = false;
        }

        private void textSearch_TextChanged(object sender, EventArgs e)
        {
            InputRules.CapitalizeFirst(sender, e);
            ApplyFilters();
        }

        private void textSearch_Enter(object sender, EventArgs e)
        {
            InputRules.SwitchToRussian(sender, e);
        }

        private void textSearch_KeyPress(object sender, KeyPressEventArgs e)
        {
            InputRules.ProductNameKeyPress(sender, e);
        }

        private void comboFilterCategory_SelectedIndexChanged(object sender, EventArgs e)
        {
            ApplyFilters();
        }

        private void comboSort_SelectedIndexChanged(object sender, EventArgs e)
        {
            ApplyFilters();
        }

        private void buttonResetFilter_Click(object sender, EventArgs e)
        {
            _loading = true;
            textSearch.Clear();
            comboFilterCategory.SelectedIndex = 0;
            comboSort.SelectedIndex = 0;
            _loading = false;
            ApplyFilters();
        }

        private void buttonPrevious_Click(object sender, EventArgs e)
        {
            _pager.Previous();
            ShowPage();
        }

        private void buttonNext_Click(object sender, EventArgs e)
        {
            _pager.Next();
            ShowPage();
        }

        private void gridProducts_SelectionChanged(object sender, EventArgs e)
        {
            if (gridProducts.CurrentRow == null)
            {
                ClearSelection();
                return;
            }

            DataRowView row = gridProducts.CurrentRow.DataBoundItem as DataRowView;
            if (row == null) return;

            _loading = true;

            _selectedArticle = Convert.ToString(row["article"]);
            textArticle.Text = _selectedArticle;
            textName.Text = Convert.ToString(row["name"]);
            comboCategory.SelectedValue = Convert.ToInt32(row["category_id"]);
            textQuantity.Text = Convert.ToString(row["quantity"]);
            textPrice.Text = Convert.ToDecimal(row["price"]).ToString("0.00");
            textDescription.Text = row["description"] == DBNull.Value
                ? string.Empty : Convert.ToString(row["description"]);

            LoadPhoto(_selectedArticle);
            _photoChanged = false;

            _loading = false;
            UpdateButtons();
        }

        private void LoadPhoto(string article)
        {
            if (picturePhoto.Image != null)
            {
                picturePhoto.Image.Dispose();
                picturePhoto.Image = null;
            }

            _photo = ProductRepository.GetPhoto(article);
            picturePhoto.Image = ToImage(_photo);
        }

        private static Image ToImage(byte[] bytes)
        {
            if (bytes == null || bytes.Length == 0) return null;
            try
            {
                using (var stream = new MemoryStream(bytes))
                {
                    using (var source = Image.FromStream(stream))
                    {
                        return new Bitmap(source);
                    }
                }
            }
            catch (Exception)
            {
                return null;
            }
        }

        private void ClearSelection()
        {
            _loading = true;

            _selectedArticle = string.Empty;
            _photo = null;
            _photoChanged = false;

            textArticle.Clear();
            textName.Clear();
            textQuantity.Clear();
            textPrice.Clear();
            textDescription.Clear();
            if (comboCategory.Items.Count > 0) comboCategory.SelectedIndex = 0;

            if (picturePhoto.Image != null)
            {
                picturePhoto.Image.Dispose();
                picturePhoto.Image = null;
            }

            _loading = false;
            UpdateButtons();
        }

        private void UpdateButtons()
        {
            if (!Session.CanEditProducts) return;

            bool filled = textArticle.Text.Trim().Length > 0 &&
                          InputRules.Normalize(textName.Text).Length > 0 &&
                          textQuantity.Text.Trim().Length > 0 &&
                          textPrice.Text.Trim().Length > 0;

            buttonAdd.Enabled = filled && _selectedArticle.Length == 0;
            buttonEdit.Enabled = filled && _selectedArticle.Length > 0;
            buttonDelete.Enabled = _selectedArticle.Length > 0;
            buttonPhotoDelete.Enabled = _photo != null;
        }

        private void Field_Changed(object sender, EventArgs e)
        {
            if (_loading) return;
            UpdateButtons();
        }

        private void buttonAdd_Click(object sender, EventArgs e)
        {
            string article = textArticle.Text.Trim().ToUpperInvariant();
            string name = InputRules.Normalize(textName.Text);
            int quantity;
            decimal price;

            if (!ValidateFields(article, name, out quantity, out price)) return;
            if (ProductRepository.Exists(article))
            {
                Navigation.Warn("Товар с артикулом " + article + " уже есть в справочнике.");
                return;
            }

            ProductRepository.Insert(article, name, SelectedCategoryId(),
                                     InputRules.Normalize(textDescription.Text),
                                     quantity, price, _photo);
            LoadData();
            Navigation.Done("Товар «" + name + "» добавлен.");
        }

        private void buttonEdit_Click(object sender, EventArgs e)
        {
            if (_selectedArticle.Length == 0) return;

            string name = InputRules.Normalize(textName.Text);
            int quantity;
            decimal price;
            if (!ValidateFields(_selectedArticle, name, out quantity, out price)) return;

            ProductRepository.Update(_selectedArticle, name, SelectedCategoryId(),
                                     InputRules.Normalize(textDescription.Text),
                                     quantity, price);
            if (_photoChanged)
                ProductRepository.SetPhoto(_selectedArticle, _photo);

            LoadData();
            Navigation.Done("Данные товара обновлены.");
        }

        private void buttonDelete_Click(object sender, EventArgs e)
        {
            if (_selectedArticle.Length == 0) return;

            if (ProductRepository.IsOrdered(_selectedArticle))
            {
                Navigation.Warn("Товар " + _selectedArticle + " удалить нельзя: " +
                                "он входит в оформленные заказы.");
                return;
            }
            if (!Navigation.ConfirmDelete("товар " + _selectedArticle)) return;

            ProductRepository.Delete(_selectedArticle);
            LoadData();
            Navigation.Done("Товар удалён.");
        }

        private void buttonClear_Click(object sender, EventArgs e)
        {
            gridProducts.ClearSelection();
            ClearSelection();
            textArticle.Focus();
        }

        private int SelectedCategoryId()
        {
            return comboCategory.SelectedValue == null
                ? 0 : Convert.ToInt32(comboCategory.SelectedValue);
        }

        private bool ValidateFields(string article, string name, out int quantity, out decimal price)
        {
            quantity = 0;
            price = 0m;

            if (article.Length < 3)
            {
                Navigation.Warn("Артикул должен содержать не менее 3 символов.");
                return false;
            }
            if (name.Length < 3)
            {
                Navigation.Warn("Наименование должно содержать не менее 3 символов.");
                return false;
            }
            if (!int.TryParse(textQuantity.Text.Trim(), out quantity) || quantity < 0)
            {
                Navigation.Warn("Количество должно быть целым неотрицательным числом.");
                return false;
            }
            if (!decimal.TryParse(textPrice.Text.Trim().Replace('.', ','),
                                  NumberStyles.Number, CultureInfo.GetCultureInfo("ru-RU"), out price)
                || price <= 0m)
            {
                Navigation.Warn("Цена должна быть положительным числом.");
                return false;
            }
            if (SelectedCategoryId() == 0)
            {
                Navigation.Warn("Выберите категорию товара.");
                return false;
            }
            return true;
        }

        private void buttonPhotoSet_Click(object sender, EventArgs e)
        {
            using (var dialog = new OpenFileDialog())
            {
                dialog.Title = "Выберите изображение товара";
                dialog.Filter = "Изображения (*.png;*.jpg;*.jpeg;*.bmp)|*.png;*.jpg;*.jpeg;*.bmp";
                if (dialog.ShowDialog(this) != DialogResult.OK) return;

                try
                {
                    _photo = ReadAndShrink(dialog.FileName);
                    _photoChanged = true;

                    if (picturePhoto.Image != null) picturePhoto.Image.Dispose();
                    picturePhoto.Image = ToImage(_photo);

                    if (_selectedArticle.Length > 0)
                    {
                        ProductRepository.SetPhoto(_selectedArticle, _photo);
                        _photoChanged = false;
                        Navigation.Done("Изображение товара сохранено.");
                    }
                    UpdateButtons();
                }
                catch (Exception ex)
                {
                    Navigation.Error("Не удалось загрузить изображение:\r\n" + ex.Message);
                }
            }
        }

        private static byte[] ReadAndShrink(string path)
        {
            const int limit = 3 * 1024 * 1024;
            byte[] raw = File.ReadAllBytes(path);
            if (raw.Length <= limit) return raw;

            using (var stream = new MemoryStream(raw))
            using (var source = Image.FromStream(stream))
            {
                int side = 600;
                double scale = Math.Min((double)side / source.Width, (double)side / source.Height);
                if (scale > 1) scale = 1;

                int width = Math.Max(1, (int)(source.Width * scale));
                int height = Math.Max(1, (int)(source.Height * scale));

                using (var small = new Bitmap(width, height))
                {
                    using (Graphics g = Graphics.FromImage(small))
                    {
                        g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;
                        g.DrawImage(source, 0, 0, width, height);
                    }
                    using (var output = new MemoryStream())
                    {
                        small.Save(output, System.Drawing.Imaging.ImageFormat.Jpeg);
                        return output.ToArray();
                    }
                }
            }
        }

        private void buttonPhotoDelete_Click(object sender, EventArgs e)
        {
            if (_photo == null) return;
            if (!Navigation.Ask("Удалить изображение товара?")) return;

            _photo = null;
            _photoChanged = true;

            if (picturePhoto.Image != null)
            {
                picturePhoto.Image.Dispose();
                picturePhoto.Image = null;
            }

            if (_selectedArticle.Length > 0)
            {
                ProductRepository.SetPhoto(_selectedArticle, null);
                _photoChanged = false;
                Navigation.Done("Изображение удалено.");
            }
            UpdateButtons();
        }

        private void textArticle_Enter(object sender, EventArgs e)
        {
            InputRules.SwitchToEnglish(sender, e);
        }

        private void textArticle_KeyPress(object sender, KeyPressEventArgs e)
        {
            InputRules.ArticleKeyPress(sender, e);
        }

        private void textName_Enter(object sender, EventArgs e)
        {
            InputRules.SwitchToRussian(sender, e);
        }

        private void textName_KeyPress(object sender, KeyPressEventArgs e)
        {
            InputRules.ProductNameKeyPress(sender, e);
        }

        private void textName_TextChanged(object sender, EventArgs e)
        {
            if (_loading) return;
            InputRules.CapitalizeFirst(sender, e);
            UpdateButtons();
        }

        private void textQuantity_KeyPress(object sender, KeyPressEventArgs e)
        {
            InputRules.DigitsKeyPress(sender, e);
        }

        private void textPrice_KeyPress(object sender, KeyPressEventArgs e)
        {
            InputRules.DecimalKeyPress(sender, e);
        }

        private void textDescription_Enter(object sender, EventArgs e)
        {
            InputRules.SwitchToRussian(sender, e);
        }

        private void textDescription_KeyPress(object sender, KeyPressEventArgs e)
        {
            InputRules.DescriptionKeyPress(sender, e);
        }

        private void buttonMenu_Click(object sender, EventArgs e)
        {
            Close();
        }
    }
}
