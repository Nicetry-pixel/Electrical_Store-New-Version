using MySql.Data.MySqlClient;
using System;
using System.Data;
using System.Windows.Forms;
using System.Drawing;
namespace Electrical_Store
{
    public partial class CreateForm : Form
    {
        private string _entityType;
        private byte[] _productImageBytes = null;
        public CreateForm(string entityType)
        {
            InitializeComponent();
            _entityType = entityType;

            this.txtUserFIO.KeyPress += new KeyPressEventHandler(this.txtUserFIO_KeyPress);
            this.txtUserFIO.TextChanged += new EventHandler(this.txtUserFIO_TextChanged);

            // Скрываем все панели по умолчанию
            panelUser.Visible = false;
            panelProduct.Visible = false;
            panelStock.Visible = false;
            panelOrder.Visible = false;

            // Показываем нужную панель и загружаем справочники
            if (_entityType == "User")
            {
                panelUser.Visible = true;
                this.Text = "Добавление пользователя";
                DataTable dtRoles = DbHelper.ExecuteQuery("SELECT id, name FROM roles");
                cmbUserRole.DataSource = dtRoles; cmbUserRole.DisplayMember = "name"; cmbUserRole.ValueMember = "id";
            }
            else if (_entityType == "Product")
            {
                panelProduct.Visible = true;
                this.Text = "Добавление товара";
                DataTable dtCat = DbHelper.ExecuteQuery("SELECT id, name FROM categories");
                cmbProdCategory.DataSource = dtCat; cmbProdCategory.DisplayMember = "name"; cmbProdCategory.ValueMember = "id";
                decimal.TryParse(txtProdPrice.Text, out decimal pPrice);
                decimal.TryParse(txtProdRetail.Text, out decimal rPrice);

            }
            else if (_entityType == "Stock")
            {
                panelStock.Visible = true;
                this.Text = "Добавление на склад";
                DataTable dtProd = DbHelper.ExecuteQuery("SELECT id, name FROM products");
                cmbStockProduct.DataSource = dtProd; cmbStockProduct.DisplayMember = "name"; cmbStockProduct.ValueMember = "id";
            }
            else if (_entityType == "Order")
            {
                panelOrder.Visible = true;
                this.Text = "Добавление заказа";
                cmbOrdStatus.Items.Clear(); cmbOrdStatus.Items.AddRange(new object[] { "new", "processing", "shipped", "delivered", "cancelled" }); cmbOrdStatus.SelectedIndex = 0;
            }
        }

        private void btnSave_Click(object sender, EventArgs e)
        {
            try
            {
                if (_entityType == "User")
                {
                    if (dateTimePicker1.Value.Date > DateTime.Now.Date)
                    {
                        MessageBox.Show("Дата приема на работу не может быть в будущем! Выберите корректную дату.",
                                        "Ошибка ввода даты", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        return; // Прерываем сохранение
                    }

                    // 1. ВАЛИДАЦИЯ
                    if (string.IsNullOrWhiteSpace(txtUserFIO.Text) || string.IsNullOrWhiteSpace(txtUserLogin.Text))
                    {
                        MessageBox.Show("Поля 'ФИО' и 'Логин' обязательны!", "Ошибка валидации", MessageBoxButtons.OK, MessageBoxIcon.Warning); return;
                    }
                    if (txtUserLogin.Text.Length < 4 || txtUserLogin.Text.Length > 32)
                    {
                        MessageBox.Show("Логин должен быть от 4 до 32 символов!", "Ошибка валидации", MessageBoxButtons.OK, MessageBoxIcon.Warning); return;
                    }
                    if (txtUserPass.Text.Length < 8 || txtUserPass.Text.Length > 64)
                    {
                        MessageBox.Show("Пароль должен быть от 8 до 64 символов!", "Ошибка валидации", MessageBoxButtons.OK, MessageBoxIcon.Warning); return;
                    }
                    if (maskedTextBox1.Text.Contains("_"))
                    {
                        MessageBox.Show("Введите номер телефона полностью!", "Ошибка валидации", MessageBoxButtons.OK, MessageBoxIcon.Warning); return;
                    }
                    if (cmbUserRole.SelectedValue == null)
                    {
                        MessageBox.Show("Выберите роль!", "Ошибка валидации", MessageBoxButtons.OK, MessageBoxIcon.Warning); return;
                    }

                    // 2. СБОР ДАННЫХ И СОХРАНЕНИЕ
                    int isActive = checkBox1.Checked ? 1 : 0;
                    string hireDate = dateTimePicker1.Value.ToString("yyyy-MM-dd");

                    string query = $@"INSERT INTO users (login, password, full_name, email, phone, role_id, hire_date, is_active) 
                              VALUES ('{txtUserLogin.Text}', '{txtUserPass.Text}', '{txtUserFIO.Text}', '{txtUserEmail.Text}', '{maskedTextBox1.Text}', {cmbUserRole.SelectedValue}, '{hireDate}', {isActive})";
                    DbHelper.ExecuteNonQuery(query);
                }
                else if (_entityType == "Product")
                {
                    if (string.IsNullOrWhiteSpace(txtProdSKU.Text) || string.IsNullOrWhiteSpace(txtProdName.Text))
                    {
                        MessageBox.Show("Артикул и Название обязательны!", "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Warning); return;
                    }
                    // Проверка на число в цене
                    if (!decimal.TryParse(txtProdPrice.Text, out decimal pPrice) || !decimal.TryParse(txtProdRetail.Text, out decimal rPrice))
                    {
                        MessageBox.Show("Введите корректные числа в цены!", "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Warning); return;
                    }

                    string query = @"INSERT INTO products (sku, name, category_id, brand, purchase_price, retail_price, image_path) 
                    VALUES (@sku, @name, @cat, @brand, @price, @retail, @image)";

                    using (var conn = DbHelper.GetConnection())
                    {
                        conn.Open();
                        using (var cmd = new MySqlCommand(query, conn))
                        {
                            cmd.Parameters.AddWithValue("@sku", txtProdSKU.Text);
                            cmd.Parameters.AddWithValue("@name", txtProdName.Text);
                            cmd.Parameters.AddWithValue("@cat", cmbProdCategory.SelectedValue);
                            cmd.Parameters.AddWithValue("@brand", txtProdBrand.Text);
                            cmd.Parameters.AddWithValue("@price", decimal.Parse(txtProdPrice.Text));
                            cmd.Parameters.AddWithValue("@retail", decimal.Parse(txtProdRetail.Text));

                            // Передаем фото (если null, то будет NULL в БД)
                            if (_productImageBytes != null)
                                cmd.Parameters.AddWithValue("@image", _productImageBytes);
                            else
                                cmd.Parameters.AddWithValue("@image", DBNull.Value);

                            cmd.ExecuteNonQuery();
                        }
                    }
                }

                // 3. УСПЕХ
                MessageBox.Show("Запись успешно добавлена!", "Успех", MessageBoxButtons.OK, MessageBoxIcon.Information);
                this.DialogResult = DialogResult.OK;
                this.Close();
            }
            catch (Exception ex)
            {
                if (ex.Message.Contains("Duplicate entry"))
                {
                    MessageBox.Show("Товар с таким артикулом (SKU) уже существует в базе данных!\nПожалуйста, введите уникальный артикул.",
                                    "Ошибка дублирования", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
                else
                {
                    MessageBox.Show("Ошибка базы данных:\n" + ex.Message, "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
               // MessageBox.Show("Ошибка при добавлении в БД!\n" + ex.Message, "Ошибка SQL", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void btnExit_Click(object sender, EventArgs e) { this.DialogResult = DialogResult.Cancel; this.Close(); }
        private void txtUserFIO_KeyPress(object sender, KeyPressEventArgs e)
        {
            // 1. Разрешаем управляющие клавиши (Backspace, Delete, стрелки и т.д.)
            if (char.IsControl(e.KeyChar)) return;

            // 2. Разрешаем пробел и дефис
            if (e.KeyChar == ' ' || e.KeyChar == '-') return;

            // 3. Блокируем всё, что не является русской буквой (кириллицей)
            // Диапазон 'А' - 'я' (включая Ё и ё)
            if (!((e.KeyChar >= 'А' && e.KeyChar <= 'я') || e.KeyChar == 'Ё' || e.KeyChar == 'ё'))
            {
                e.Handled = true; // Отменяем ввод символа
            }
        }
        private void txtUserFIO_TextChanged(object sender, EventArgs e)
        {
            // Проверка, чтобы не вызвать бесконечный цикл, если текст не менялся
            if (string.IsNullOrEmpty(txtUserFIO.Text)) return;

            int cursorPosition = txtUserFIO.SelectionStart; // Запоминаем позицию курсора

            // Автоматически делаем первую букву каждого слова заглавной
            System.Globalization.TextInfo textInfo = new System.Globalization.CultureInfo("ru-RU", false).TextInfo;
            txtUserFIO.Text = textInfo.ToTitleCase(txtUserFIO.Text.ToLower());

            // Возвращаем курсор на место, чтобы он не прыгал в конец
            txtUserFIO.SelectionStart = cursorPosition;
        }
        private void btnUploadPhoto_Click(object sender, EventArgs e)
        {
            OpenFileDialog ofd = new OpenFileDialog();
            ofd.Filter = "Image Files|*.jpg;*.jpeg;*.png;*.bmp";

            if (ofd.ShowDialog() == DialogResult.OK)
            {
                try
                {
                    // 1. Проверка размера файла (не более 5 МБ)
                    System.IO.FileInfo fileInfo = new System.IO.FileInfo(ofd.FileName);
                    if (fileInfo.Length > 5 * 1024 * 1024) // 5 МБ = 5 * 1024 * 1024 байт
                    {
                        MessageBox.Show("Размер файла превышает 5 МБ! Выберите картинку меньше.", "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        return;
                    }

                    // 2. Загрузка в PictureBox (для предпросмотра)
                    picProductPreview.Image = Image.FromFile(ofd.FileName);

                    // 3. Сохранение в массив байтов (для БД)
                    _productImageBytes = System.IO.File.ReadAllBytes(ofd.FileName);
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Ошибка загрузки фото: " + ex.Message);
                }
            }
        }
    }
}