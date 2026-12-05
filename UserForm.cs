using System;
using System.Data;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace Electrical_Store
{
    public partial class UserForm : Form
    {
        private int currentPage = 1;
        private int pageSize = 10;
        private int totalRecords = 0;
        private string searchTerm = "";

        public UserForm()
        {
            InitializeComponent();
            this.FormClosing += UserForm_FormClosing;

            comboBox1.Items.AddRange(new object[] { "5", "10", "20", "50" });
            comboBox1.SelectedItem = "10";
            comboBox1.SelectedIndexChanged += (s, e) => {
                if (int.TryParse(comboBox1.SelectedItem.ToString(), out int size))
                {
                    pageSize = size; currentPage = 1; LoadUsers();
                }
            };

            this.txtSearch.TextChanged += (s, e) =>
            {
                searchTerm = txtSearch.Text.Trim();
                currentPage = 1;
                LoadUsers();
            };

            if (this.cmbSort != null)
                this.cmbSort.SelectedIndexChanged += (s, e) => { currentPage = 1; LoadUsers(); };

            if (buttonPrev != null) buttonPrev.Click += (s, e) => { if (currentPage > 1) { currentPage--; LoadUsers(); } };
            if (buttonNext != null) buttonNext.Click += (s, e) => { if (currentPage < (int)Math.Ceiling((double)totalRecords / pageSize)) { currentPage++; LoadUsers(); } };

            //try { this.btnExportCsv.Click += new EventHandler(this.btnExportCsv_Click); } catch { }
            //try { this.btnImportCsv.Click += new EventHandler(this.btnImportCsv_Click); } catch { }

            LoadUsers();
        }

        /// <summary>
        /// Обеспечивает корректный возврат в меню администратора при закрытии формы через крестик.
        /// </summary>
        private void UserForm_FormClosing(object sender, FormClosingEventArgs e)
        {
            if (e.CloseReason == CloseReason.UserClosing)
            {
                new AdminForm().ShowDialog();
            }
        }

        /// <summary>
        /// Загружает список пользователей с учетом поиска, сортировки и пагинации, а также применяет форматирование.
        /// </summary>
        private void LoadUsers()
        {
            try
            {
                string whereClause = "";
                if (!string.IsNullOrEmpty(searchTerm))
                {
                    whereClause = $"WHERE u.full_name LIKE '%{searchTerm}%' OR u.login LIKE '%{searchTerm}%'";
                }

                string orderBy = "ORDER BY u.full_name ASC";
                try
                {
                    if (cmbSort != null && cmbSort.SelectedIndex == 1) orderBy = "ORDER BY u.full_name DESC";
                    if (cmbSort != null && cmbSort.SelectedIndex == 2) orderBy = "ORDER BY u.is_active DESC";
                }
                catch { }

                DataTable dtCount = DbHelper.ExecuteQuery($"SELECT COUNT(*) FROM users u {whereClause}");
                totalRecords = Convert.ToInt32(dtCount.Rows[0][0]);

                int offset = (currentPage - 1) * pageSize;
                string query = $@"SELECT u.id, u.login, u.full_name, u.email, u.phone, r.name as role_name, u.is_active 
                                  FROM users u 
                                  JOIN roles r ON u.role_id = r.id 
                                  {whereClause}
                                  {orderBy}
                                  LIMIT {pageSize} OFFSET {offset}";

                dataGridView1.DataSource = DbHelper.ExecuteQuery(query);

                if (dataGridView1.Columns["id"] != null) dataGridView1.Columns["id"].Visible = false;
                if (dataGridView1.Columns["login"] != null) dataGridView1.Columns["login"].HeaderText = "Логин";
                if (dataGridView1.Columns["full_name"] != null) dataGridView1.Columns["full_name"].HeaderText = "ФИО";
                if (dataGridView1.Columns["email"] != null) dataGridView1.Columns["email"].HeaderText = "Email";
                if (dataGridView1.Columns["phone"] != null) dataGridView1.Columns["phone"].HeaderText = "Телефон";
                if (dataGridView1.Columns["role_name"] != null) dataGridView1.Columns["role_name"].HeaderText = "Роль";
                if (dataGridView1.Columns["is_active"] != null) dataGridView1.Columns["is_active"].HeaderText = "Активен";

                dataGridView1.CellFormatting -= DataGridView1_CellFormatting;
                dataGridView1.CellFormatting += DataGridView1_CellFormatting;

                if (label1 != null) label1.Text = $"Всего записей: {totalRecords} | Стр. {currentPage} из {Math.Max(1, (int)Math.Ceiling((double)totalRecords / pageSize))}";
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка при загрузке пользователей: " + ex.Message, "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        /// <summary>
        /// Маскирует персональные данные (ФИО и телефон) и выделяет цветом неактивные учетные записи.
        /// </summary>
        private void DataGridView1_CellFormatting(object sender, DataGridViewCellFormattingEventArgs e)
        {
            if (e.ColumnIndex < 0 || e.Value == null || dataGridView1.Columns.Count == 0) return;

            if (dataGridView1.Columns["full_name"] != null && e.ColumnIndex == dataGridView1.Columns["full_name"].Index)
                e.Value = Utils.MaskName(e.Value.ToString());

            if (dataGridView1.Columns["phone"] != null && e.ColumnIndex == dataGridView1.Columns["phone"].Index)
                e.Value = Utils.MaskPhone(e.Value.ToString());

            if (dataGridView1.Columns["is_active"] != null && e.ColumnIndex == dataGridView1.Columns["is_active"].Index)
            {
                if (e.Value.ToString() == "0" || e.Value.ToString() == "False")
                    e.CellStyle.BackColor = Color.LightCoral;
            }
        }

        /// <summary>
        /// Открывает форму добавления нового пользователя.
        /// </summary>
        private void buttonAdd_Click(object sender, EventArgs e)
        {
            if (new CreateForm("User").ShowDialog() == DialogResult.OK)
            {
                currentPage = 1;
                LoadUsers();
            }
        }

        /// <summary>
        /// Открывает форму редактирования выбранного пользователя.
        /// </summary>
        private void buttonEdit_Click(object sender, EventArgs e)
        {
            if (dataGridView1.SelectedRows.Count > 0 && dataGridView1.SelectedRows[0].Cells["id"].Value != null)
            {
                int id = Convert.ToInt32(dataGridView1.SelectedRows[0].Cells["id"].Value);
                if (new InsertForm("User", id).ShowDialog() == DialogResult.OK)
                {
                    LoadUsers();
                }
            }
            else
            {
                MessageBox.Show("Пожалуйста, выберите пользователя для редактирования.", "Внимание", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        /// <summary>
        /// Возвращает в меню администратора.
        /// </summary>
        private void buttonExit_Click(object sender, EventArgs e)
        {
            AdminForm admin = new AdminForm();
            admin.Show();
            this.Hide();
        }

        /// <summary>
        /// Обрабатывает удаление пользователя по двойному клику с проверкой на наличие связанных заказов.
        /// </summary>
        private void dataGridView1_CellContentDoubleClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex >= 0 && dataGridView1.Rows[e.RowIndex].Cells["id"].Value != null)
            {
                int id = Convert.ToInt32(dataGridView1.Rows[e.RowIndex].Cells["id"].Value);
                string fullName = dataGridView1.Rows[e.RowIndex].Cells["full_name"].Value.ToString();

                if (MessageBox.Show($"Вы точно хотите удалить пользователя:\n{fullName}?", "Подтверждение удаления", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) == DialogResult.Yes)
                {
                    try
                    {
                        DbHelper.ExecuteNonQuery($"DELETE FROM users WHERE id = {id}");
                        MessageBox.Show("Пользователь успешно удален.", "Успех", MessageBoxButtons.OK, MessageBoxIcon.Information);
                        LoadUsers();
                    }
                    catch (Exception ex)
                    {
                        if (ex.Message.Contains("foreign key") || ex.Message.Contains("Cannot delete"))
                            MessageBox.Show("Невозможно удалить пользователя, так как у него есть связанные заказы или поставки.", "Запрещено", MessageBoxButtons.OK, MessageBoxIcon.Stop);
                        else
                            MessageBox.Show("Ошибка при удалении: " + ex.Message, "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }
                }
            }
        }

        /// <summary>
        /// Экспортирует список пользователей в файл CSV и сообщает путь к нему.
        /// </summary>
        private void btnExportCsv_Click(object sender, EventArgs e)
        {
            if (dataGridView1.Rows.Count == 0) return;
            SaveFileDialog sfd = new SaveFileDialog { Filter = "CSV|*.csv", FileName = $"Users_{DateTime.Now:yyyyMMdd}.csv" };
            if (sfd.ShowDialog() == DialogResult.OK)
            {
                try
                {
                    using (StreamWriter sw = new StreamWriter(sfd.FileName, false, System.Text.Encoding.UTF8))
                    {
                        for (int i = 0; i < dataGridView1.Columns.Count; i++) sw.Write(dataGridView1.Columns[i].HeaderText + (i == dataGridView1.Columns.Count - 1 ? "" : ";"));
                        sw.WriteLine();
                        foreach (DataGridViewRow row in dataGridView1.Rows)
                        {
                            for (int i = 0; i < dataGridView1.Columns.Count; i++) sw.Write((row.Cells[i].Value?.ToString() ?? "") + (i == dataGridView1.Columns.Count - 1 ? "" : ";"));
                            sw.WriteLine();
                        }
                    }
                    MessageBox.Show($"Файл успешно сохранен:\n{sfd.FileName}", "Экспорт завершен", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                catch (Exception ex) { MessageBox.Show("Ошибка при экспорте: " + ex.Message); }
            }
        }

        /// <summary>
        /// Импортирует пользователей из файла CSV.
        /// </summary>
        private void btnImportCsv_Click(object sender, EventArgs e)
        {
            OpenFileDialog ofd = new OpenFileDialog { Filter = "CSV|*.csv" };
            if (ofd.ShowDialog() == DialogResult.OK)
            {
                try
                {
                    string[] lines = File.ReadAllLines(ofd.FileName);
                    int success = 0;
                    for (int i = 1; i < lines.Length; i++)
                    {
                        string[] p = lines[i].Split(';');
                        if (p.Length >= 5)
                        {
                            string query = $@"INSERT INTO users (login, full_name, email, phone, role_id, password) 
                                    VALUES ('{p[1]}', '{p[2]}', '{p[3]}', '{p[4]}', 3, 'default123')";
                            DbHelper.ExecuteNonQuery(query);
                            success++;
                        }
                    }
                    MessageBox.Show($"Успешно импортировано {success} пользователей.", "Импорт завершен", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    LoadUsers();
                }
                catch (Exception ex) { MessageBox.Show("Ошибка импорта: " + ex.Message); }
            }
        }

        private void удалитьToolStripMenuItem_Click(object sender, EventArgs e)
        {
            if (dataGridView1.SelectedRows.Count > 0)
            {
                int id = Convert.ToInt32(dataGridView1.SelectedRows[0].Cells["id"].Value);
                if (MessageBox.Show("Удалить?", "Подтверждение", MessageBoxButtons.YesNo) == DialogResult.Yes)
                {
                    try { DbHelper.ExecuteNonQuery($"DELETE FROM users WHERE id = {id}"); LoadUsers(); }
                    catch (Exception ex) { MessageBox.Show("Ошибка: " + ex.Message); }
                }
            }
        }

        private void UserForm_Load(object sender, EventArgs e)
        {

        }
    }
}