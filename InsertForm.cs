using System;
using System.Data;
using System.Windows.Forms;
using System.Drawing;
using MySql.Data.MySqlClient; // ОБЯЗАТЕЛЬНО для параметров фото

namespace Electrical_Store
{
    public partial class InsertForm : Form
    {
        private string _entityType;
        private byte[] _productImageBytes = null;
        private int _id;

        public InsertForm(string entityType, int id)
        {
            InitializeComponent();
            _entityType = entityType;
            _id = id;

            // Привязка валидации ФИО
            this.txtUserFIO.KeyPress += new KeyPressEventHandler(this.txtUserFIO_KeyPress);
            this.txtUserFIO.TextChanged += new EventHandler(this.txtUserFIO_TextChanged);

            // Привязка кнопки загрузки фото (если она не привязана в дизайнере)
            try { this.btnUploadPhoto.Click += new EventHandler(this.btnUploadPhoto_Click); } catch { }

            panelUser.Visible = false;
            panelProduct.Visible = false;
            panelStock.Visible = false;
            panelOrder.Visible = false;

            if (_entityType == "User")
            {
                panelUser.Visible = true;
                this.Text = "Редактирование пользователя";
                DataTable dtRoles = DbHelper.ExecuteQuery("SELECT id, name FROM roles");
                cmbUserRole.DataSource = dtRoles; cmbUserRole.DisplayMember = "name"; cmbUserRole.ValueMember = "id";
                LoadUserData();
            }
            else if (_entityType == "Product")
            {
                panelProduct.Visible = true;
                this.Text = "Редактирование товара";
                DataTable dtCat = DbHelper.ExecuteQuery("SELECT id, name FROM categories");
                cmbProdCategory.DataSource = dtCat; cmbProdCategory.DisplayMember = "name"; cmbProdCategory.ValueMember = "id";

                // --- ДОБАВЛЕНО: Вызов загрузки данных товара ---
                LoadProductData();
            }
            else if (_entityType == "Stock")
            {
                panelStock.Visible = true;
                this.Text = "Редактирование склада";
                DataTable dtProd = DbHelper.ExecuteQuery("SELECT id, name FROM products");
                cmbStockProduct.DataSource = dtProd; cmbStockProduct.DisplayMember = "name"; cmbStockProduct.ValueMember = "id";
                LoadStockData();
            }
            else if (_entityType == "Order")
            {
                panelOrder.Visible = true;
                this.Text = "Редактирование заказа";
                cmbOrdStatus.Items.Clear(); cmbOrdStatus.Items.AddRange(new object[] { "new", "processing", "shipped", "delivered", "cancelled" });
                LoadOrderData();
            }
        }

        private void LoadUserData()
        {
            DataTable dt = DbHelper.ExecuteQuery($"SELECT * FROM users WHERE id = {_id}");
            if (dt.Rows.Count > 0)
            {
                DataRow r = dt.Rows[0];
                txtUserFIO.Text = r["full_name"].ToString(); txtUserLogin.Text = r["login"].ToString();
                txtUserPass.Text = r["password"].ToString(); txtUserEmail.Text = r["email"].ToString();
                maskedTextBox1.Text = r["phone"].ToString(); cmbUserRole.SelectedValue = r["role_id"];
                if (r["hire_date"] != DBNull.Value)
                    dateTimePicker1.Value = Convert.ToDateTime(r["hire_date"]);

                checkBox1.Checked = Convert.ToInt32(r["is_active"]) == 1;
            }
        }

        // --- ОБНОВЛЕННЫЙ МЕТОД: Загрузка картинки из BLOB ---
        private void LoadProductData()
        {
            DataTable dt = DbHelper.ExecuteQuery($"SELECT * FROM products WHERE id = {_id}");
            if (dt.Rows.Count > 0)
            {
                DataRow r = dt.Rows[0];
                txtProdSKU.Text = r["sku"].ToString();
                txtProdName.Text = r["name"].ToString();
                cmbProdCategory.SelectedValue = r["category_id"];
                txtProdBrand.Text = r["brand"].ToString();
                txtProdPrice.Text = r["purchase_price"].ToString();
                txtProdRetail.Text = r["retail_price"].ToString();

                // Загрузка фото (если в БД не NULL)
                if (r["image_path"] != DBNull.Value)
                {
                    _productImageBytes = (byte[])r["image_path"];
                    using (var ms = new System.IO.MemoryStream(_productImageBytes))
                    {
                        picProductPreview.Image = Image.FromStream(ms);
                    }
                }
            }
        }

        private void LoadStockData()
        {
            DataTable dt = DbHelper.ExecuteQuery($"SELECT * FROM stock WHERE id = {_id}");
            if (dt.Rows.Count > 0)
            {
                DataRow r = dt.Rows[0];
                cmbStockProduct.SelectedValue = r["product_id"]; txtStockQty.Text = r["quantity"].ToString();
                txtStockMin.Text = r["min_stock_level"].ToString(); txtStockLoc.Text = r["location"].ToString();
            }
        }

        private void LoadOrderData()
        {
            DataTable dt = DbHelper.ExecuteQuery($"SELECT * FROM orders WHERE id = {_id}");
            if (dt.Rows.Count > 0)
            {
                DataRow r = dt.Rows[0];

                if (r["status"].ToString() == "delivered" || r["status"].ToString() == "cancelled")
                {
                    MessageBox.Show("Этот заказ завершен или отменен. Редактирование заблокировано.", "Внимание", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    btnSave.Enabled = false;
                    foreach (Control c in panelOrder.Controls) c.Enabled = false;
                }

                txtOrdNumber.Text = r["order_number"].ToString(); txtOrdCust.Text = r["customer_name"].ToString();
                txtOrdPhone.Text = r["customer_phone"].ToString(); cmbOrdStatus.Text = r["status"].ToString();
                txtOrdTotal.Text = r["total_amount"].ToString();
            }
        }

        private void btnSave_Click(object sender, EventArgs e)
        {
            if (_entityType == "Order" && (cmbOrdStatus.Text == "delivered" || cmbOrdStatus.Text == "cancelled"))
            {
                MessageBox.Show("Завершенный заказ нельзя редактировать!", "Запрещено", MessageBoxButtons.OK, MessageBoxIcon.Stop);
                return;
            }

            if (MessageBox.Show("Точно ли вы хотите изменить запись?", "Подтверждение", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
                return;

            try
            {
                if (_entityType == "User")
                {
                    if (dateTimePicker1.Value.Date > DateTime.Now.Date)
                    {
                        MessageBox.Show("Дата приема на работу не может быть в будущем!", "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        return;
                    }

                    int isActive = checkBox1.Checked ? 1 : 0;
                    string hireDate = dateTimePicker1.Value.ToString("yyyy-MM-dd");
                    string phone = maskedTextBox1.Text;

                    string query = $@"UPDATE users SET 
                                login='{txtUserLogin.Text}', 
                                password='{txtUserPass.Text}', 
                                full_name='{txtUserFIO.Text}', 
                                email='{txtUserEmail.Text}', 
                                phone='{phone}', 
                                role_id={cmbUserRole.SelectedValue},
                                hire_date='{hireDate}',
                                is_active={isActive}
                              WHERE id={_id}";

                    DbHelper.ExecuteNonQuery(query);
                }
                else if (_entityType == "Product")
                {
                    decimal.TryParse(txtProdPrice.Text, out decimal pPrice);
                    decimal.TryParse(txtProdRetail.Text, out decimal rPrice);

                    // --- ОБНОВЛЕННЫЙ ЗАПРОС С ПАРАМЕТРАМИ ДЛЯ ФОТО ---
                    string query = @"UPDATE products SET 
                                        sku=@sku, 
                                        name=@name, 
                                        category_id=@cat, 
                                        brand=@brand, 
                                        purchase_price=@price, 
                                        retail_price=@retail,
                                        image_path=@image
                                     WHERE id=@id";

                    using (var conn = DbHelper.GetConnection())
                    {
                        conn.Open();
                        using (var cmd = new MySqlCommand(query, conn))
                        {
                            cmd.Parameters.AddWithValue("@sku", txtProdSKU.Text);
                            cmd.Parameters.AddWithValue("@name", txtProdName.Text);
                            cmd.Parameters.AddWithValue("@cat", cmbProdCategory.SelectedValue);
                            cmd.Parameters.AddWithValue("@brand", txtProdBrand.Text);
                            cmd.Parameters.AddWithValue("@price", pPrice);
                            cmd.Parameters.AddWithValue("@retail", rPrice);
                            cmd.Parameters.AddWithValue("@id", _id);

                            // Сохраняем фото, если оно было выбрано
                            if (_productImageBytes != null)
                                cmd.Parameters.AddWithValue("@image", _productImageBytes);
                            else
                                cmd.Parameters.AddWithValue("@image", DBNull.Value);

                            cmd.ExecuteNonQuery();
                        }
                    }
                }
                else if (_entityType == "Stock")
                {
                    int.TryParse(txtStockQty.Text, out int qty);
                    int.TryParse(txtStockMin.Text, out int min);
                    string query = $@"UPDATE stock SET product_id={cmbStockProduct.SelectedValue}, quantity={qty}, min_stock_level={min}, location='{txtStockLoc.Text}' WHERE id={_id}";
                    DbHelper.ExecuteNonQuery(query);
                }
                else if (_entityType == "Order")
                {
                    decimal.TryParse(txtOrdTotal.Text, out decimal total);
                    string query = $@"UPDATE orders SET order_number='{txtOrdNumber.Text}', customer_name='{txtOrdCust.Text}', customer_phone='{txtOrdPhone.Text}', status='{cmbOrdStatus.Text}', total_amount={total.ToString(System.Globalization.CultureInfo.InvariantCulture)} WHERE id={_id}";
                    DbHelper.ExecuteNonQuery(query);
                }

                MessageBox.Show("Запись успешно обновлена!", "Успех", MessageBoxButtons.OK, MessageBoxIcon.Information);
                this.DialogResult = DialogResult.OK;
                this.Close();
            }
            catch (Exception ex)
            {
                if (ex.Message.Contains("Duplicate entry"))
                {
                    MessageBox.Show("Запись с таким уникальным полем (например, Артикул или Логин) уже существует!\nВведите другие данные.",
                                    "Ошибка дублирования", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
                else
                {
                    MessageBox.Show("Ошибка базы данных:\n" + ex.Message, "Ошибка SQL", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }

        private void btnExit_Click(object sender, EventArgs e) { this.DialogResult = DialogResult.Cancel; this.Close(); }

        private void txtUserFIO_KeyPress(object sender, KeyPressEventArgs e)
        {
            if (char.IsControl(e.KeyChar)) return;
            if (e.KeyChar == ' ' || e.KeyChar == '-') return;
            if (!((e.KeyChar >= 'А' && e.KeyChar <= 'я') || e.KeyChar == 'Ё' || e.KeyChar == 'ё'))
                e.Handled = true;
        }

        private void txtUserFIO_TextChanged(object sender, EventArgs e)
        {
            if (string.IsNullOrEmpty(txtUserFIO.Text)) return;
            int cursorPosition = txtUserFIO.SelectionStart;
            System.Globalization.TextInfo textInfo = new System.Globalization.CultureInfo("ru-RU", false).TextInfo;
            txtUserFIO.Text = textInfo.ToTitleCase(txtUserFIO.Text.ToLower());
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
                    System.IO.FileInfo fileInfo = new System.IO.FileInfo(ofd.FileName);
                    if (fileInfo.Length > 5 * 1024 * 1024)
                    {
                        MessageBox.Show("Размер файла превышает 5 МБ! Выберите картинку меньше.", "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        return;
                    }

                    picProductPreview.Image = Image.FromFile(ofd.FileName);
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