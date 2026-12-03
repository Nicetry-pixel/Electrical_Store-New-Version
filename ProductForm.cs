using System;
using System.Data;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace Electrical_Store
{
    public partial class ProductForm : Form
    {
        private int currentPage = 1;
        private int pageSize = 10;
        private int totalRecords = 0;
        private string searchTerm = "";
        private bool _canEdit;
        private int _selectedProductId = -1;
        private Panel _selectedCard = null;

        public ProductForm(bool canEdit = true)
        {
            InitializeComponent();
            _canEdit = canEdit;

            if (!_canEdit)
            {
                if (button1 != null) button1.Visible = false; // Добавить
                if (button2 != null) button2.Visible = false; // Изменить
            }

            if (Session.CurrentUserRoleId == 1 && button5 != null)
                button5.Visible = false; // Корзина недоступна Админу

            this.btnSearch.Click += (s, e) => { searchTerm = txtSearch.Text.Trim(); currentPage = 1; LoadProducts(); };
            this.cmbSort.SelectedIndexChanged += (s, e) => { currentPage = 1; LoadProducts(); };

            LoadProducts();
        }

        private void LoadProducts()
        {
            try
            {
                string whereClause = string.IsNullOrEmpty(searchTerm)
                    ? ""
                    : $"WHERE p.name LIKE '%{searchTerm}%' OR p.sku LIKE '%{searchTerm}%'";

                DataTable dtCount = DbHelper.ExecuteQuery($"SELECT COUNT(*) FROM products p {whereClause}");
                totalRecords = Convert.ToInt32(dtCount.Rows[0][0]);

                int offset = (currentPage - 1) * pageSize;
                string query = $@"SELECT p.id, p.sku, p.name, c.name as category, p.brand, p.retail_price, p.warranty_months, p.image_path 
                                  FROM products p 
                                  LEFT JOIN categories c ON p.category_id = c.id 
                                  {whereClause} 
                                  ORDER BY p.name ASC
                                  LIMIT {pageSize} OFFSET {offset}";

                DataTable dt = DbHelper.ExecuteQuery(query);
                flowLayoutPanel1.Controls.Clear();

                foreach (DataRow row in dt.Rows)
                {
                    CreateProductCard(
                        Convert.ToInt32(row["id"]),
                        row["sku"].ToString(),
                        row["name"].ToString(),
                        row["category"]?.ToString() ?? "Без категории",
                        row["brand"]?.ToString() ?? "Без бренда",
                        Convert.ToDecimal(row["retail_price"]),
                        Convert.ToInt32(row["warranty_months"]),
                        row["image_path"] != DBNull.Value ? (byte[])row["image_path"] : null
                    );
                }

                if (label1 != null) label1.Text = $"Всего записей: {totalRecords} | Стр. {currentPage} из {Math.Max(1, (int)Math.Ceiling((double)totalRecords / pageSize))}";
            }
            catch (Exception ex) { MessageBox.Show("Ошибка: " + ex.Message); }
        }

        private void CreateProductCard(int id, string sku, string name, string category, string brand, decimal price, int warranty, byte[] imageBytes)
        {
            Panel card = new Panel { Size = new Size(220, 350), BackColor = Color.White, BorderStyle = BorderStyle.FixedSingle, Margin = new Padding(10), Cursor = Cursors.Hand, Tag = id };

            PictureBox pic = new PictureBox { Size = new Size(200, 150), Location = new Point(10, 10), SizeMode = PictureBoxSizeMode.Zoom };

            // Загрузка фото из BLOB (MEDIUMBLOB)
            if (imageBytes != null && imageBytes.Length > 0)
            {
                using (var ms = new MemoryStream(imageBytes))
                {
                    pic.Image = Image.FromStream(ms);
                }
            }
            else
            {
                pic.BackColor = Color.LightGray; // Заглушка
            }
            card.Controls.Add(pic);

            Label lblPrice = new Label { Text = $"{price:N0} ₽", Font = new Font("Verdana", 14F, FontStyle.Bold), ForeColor = Color.Red, Location = new Point(10, 170), AutoSize = true };
            card.Controls.Add(lblPrice);

            Label lblName = new Label { Text = name, Font = new Font("Verdana", 9F, FontStyle.Regular), Location = new Point(10, 205), Size = new Size(200, 40) };
            card.Controls.Add(lblName);

            Label lblInfo = new Label { Text = $"{brand} | Гарантия: {warranty} мес.", Font = new Font("Verdana", 8F), ForeColor = Color.Gray, Location = new Point(10, 250), AutoSize = true };
            card.Controls.Add(lblInfo);

            // Выделение
            EventHandler cardClick = (s, e) => {
                if (_selectedCard != null) _selectedCard.BackColor = Color.White;
                _selectedCard = card; _selectedCard.BackColor = Color.LightBlue;
                _selectedProductId = id;
            };
            card.Click += cardClick; pic.Click += cardClick; lblName.Click += cardClick; lblPrice.Click += cardClick; lblInfo.Click += cardClick;

            // Удаление
            if (_canEdit || Session.CurrentUserRoleId == 1)
            {
                Button btnDelete = new Button { Text = "Удалить", BackColor = Color.Black, ForeColor = Color.White, FlatStyle = FlatStyle.Flat, Location = new Point(10, 280), Size = new Size(200, 40) };
                btnDelete.Click += (s, e) => DeleteProduct(id, name);
                card.Controls.Add(btnDelete);
            }

            if (_canEdit)
            {
                card.DoubleClick += (s, e) => { if (new InsertForm("Product", id).ShowDialog() == DialogResult.OK) LoadProducts(); };
            }

            flowLayoutPanel1.Controls.Add(card);
        }

        private void DeleteProduct(int id, string productName)
        {
            if (MessageBox.Show($"Удалить товар {productName}?", "Подтверждение", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) == DialogResult.Yes)
            {
                try { DbHelper.ExecuteNonQuery($"DELETE FROM products WHERE id = {id}"); LoadProducts(); }
                catch (Exception ex) { MessageBox.Show("Невозможно удалить (товар в заказах/на складе).\n" + ex.Message); }
            }
        }

        private void buttonAdd_Click(object sender, EventArgs e) { if (new CreateForm("Product").ShowDialog() == DialogResult.OK) { currentPage = 1; LoadProducts(); } }
        private void buttonEdit_Click(object sender, EventArgs e) { if (_selectedProductId != -1) { if (new InsertForm("Product", _selectedProductId).ShowDialog() == DialogResult.OK) LoadProducts(); } else MessageBox.Show("Выберите карточку."); }
        private void buttonExit_Click(object sender, EventArgs e) { if (Session.CurrentUserRoleId == 2) new MechendaizerForm().Show(); else if (Session.CurrentUserRoleId == 1) new AdminForm().Show(); else new BuyerForm().Show(); this.Close(); }
        private void button5_Click(object sender, EventArgs e) { new BukketForm().ShowDialog(); }
    }
}