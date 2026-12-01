using System;
using System.Data;
using System.Drawing;
using System.Windows.Forms;

namespace Electrical_Store
{
    public partial class UserForm : Form
    {
        private int currentPage = 1;
        private int pageSize = 10;
        private int totalRecords = 0;

        public UserForm()
        {
            InitializeComponent();

            // В конструкторе формы UserForm:
            dataGridView1.CellFormatting += (s, ev) => {
                if (ev.ColumnIndex == dataGridView1.Columns["full_name"].Index && ev.Value != null)
                    ev.Value = Utils.MaskName(ev.Value.ToString());
                if (ev.ColumnIndex == dataGridView1.Columns["phone"].Index && ev.Value != null)
                    ev.Value = Utils.MaskPhone(ev.Value.ToString());
            };

            // --- НАСТРОЙКА DataGridView ---
            dataGridView1.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            dataGridView1.MultiSelect = false;
            dataGridView1.ReadOnly = true;
            dataGridView1.AllowUserToAddRows = false;

            // Растягивание колонок на всю ширину
            dataGridView1.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;

            // Фиксируем шрифт (чтобы он не плющился при растягивании формы)
            dataGridView1.DefaultCellStyle.Font = new Font("Verdana", 10F, FontStyle.Regular);
            dataGridView1.ColumnHeadersDefaultCellStyle.Font = new Font("Verdana", 10F, FontStyle.Bold);
            dataGridView1.RowTemplate.Height = 30; // Высота строк

            // --- ИСПРАВЛЕНИЕ КНОПКИ "ДОБАВИТЬ" ---
            button1.Text = "Добавить";
            button1.BackColor = Color.Black;
            button1.ForeColor = Color.WhiteSmoke;

            try
            {
                cmbSort.Items.Clear();
                cmbSort.Items.AddRange(new object[] {
                    "Сначала новые",
                    "Сначала старые",
                    "Сумма (по убыванию)",
                    "Сумма (по возрастанию)"
                });
                cmbSort.SelectedIndex = 0;
                cmbSort.SelectedIndexChanged += (s, e) => { currentPage = 1; LoadUsers(); };
            }
            catch { }

            cmbPageSize.Items.Clear();
            cmbPageSize.Items.AddRange(new object[] { "5", "10", "20", "50" });
            cmbPageSize.SelectedItem = pageSize.ToString();

            DataTable dtRoles = DbHelper.ExecuteQuery("SELECT id, name FROM roles");
            DataRow row = dtRoles.NewRow();
            row["id"] = 0; row["name"] = "Все роли";
            dtRoles.Rows.InsertAt(row, 0);

            cmbSort.DataSource = dtRoles;
            cmbSort.DisplayMember = "name";
            cmbSort.ValueMember = "id";

            cmbSort.SelectedIndexChanged += (s, e) => { currentPage = 1; LoadUsers(); };
            btnResetFilter.Click += (s, e) => { cmbSort.SelectedIndex = 0; txtSearch.Clear(); currentPage = 1; LoadUsers(); };
        }


        private string searchTerm = "";


        private void LoadUsers()
        {
            try
            {
                string whereClause = "";
                if (!string.IsNullOrEmpty(searchTerm))
                {
                    whereClause += $"AND (u.full_name LIKE '%{searchTerm}%' OR u.login LIKE '%{searchTerm}%') ";
                }

                if (cmbSort.SelectedValue != null && Convert.ToInt32(cmbSort.SelectedValue) > 0)
                {
                    whereClause += $"AND (u.role_id = {cmbSort.SelectedValue}) ";
                }

                if (!string.IsNullOrEmpty(whereClause))
                {
                    whereClause = "WHERE " + whereClause.Substring(4);
                }

                // 3. Подсчет
                DataTable dtCount = DbHelper.ExecuteQuery($"SELECT COUNT(*) FROM users u {whereClause}");
                totalRecords = Convert.ToInt32(dtCount.Rows[0][0]);

                // 4. Загрузка
                int offset = (currentPage - 1) * pageSize;
                string query = $@"SELECT u.id, u.login, u.full_name, u.email, u.phone, r.name as role_name, u.is_active 
                          FROM users u 
                          JOIN roles r ON u.role_id = r.id 
                          {whereClause}
                          LIMIT {pageSize} OFFSET {offset}";

                DataTable dt = DbHelper.ExecuteQuery(query);
                dataGridView1.DataSource = dt;

                // Безопасная настройка заголовков
                if (dataGridView1.Columns["id"] != null) dataGridView1.Columns["id"].Visible = false;
                if (dataGridView1.Columns["login"] != null) dataGridView1.Columns["login"].HeaderText = "Логин";
                if (dataGridView1.Columns["full_name"] != null) dataGridView1.Columns["full_name"].HeaderText = "ФИО";
                if (dataGridView1.Columns["email"] != null) dataGridView1.Columns["email"].HeaderText = "Email";
                if (dataGridView1.Columns["phone"] != null) dataGridView1.Columns["phone"].HeaderText = "Телефон";
                if (dataGridView1.Columns["role_name"] != null) dataGridView1.Columns["role_name"].HeaderText = "Роль";
                if (dataGridView1.Columns["is_active"] != null) dataGridView1.Columns["is_active"].HeaderText = "Активен";

                // Форматирование (цвет + маскировка)
                dataGridView1.CellFormatting -= DataGridView1_CellFormatting;
                dataGridView1.CellFormatting += DataGridView1_CellFormatting;

                UpdatePageButtons();
            }
            catch (Exception ex) { MessageBox.Show("Ошибка: " + ex.Message); }
        }

        private void DataGridView1_CellFormatting(object sender, DataGridViewCellFormattingEventArgs e)
        {
            if (e.ColumnIndex < 0 || e.Value == null || dataGridView1.Columns.Count == 0) return;

            // Маскировка ФИО и Телефона
            if (dataGridView1.Columns["full_name"] != null && e.ColumnIndex == dataGridView1.Columns["full_name"].Index)
                e.Value = Utils.MaskName(e.Value.ToString());
            if (dataGridView1.Columns["phone"] != null && e.ColumnIndex == dataGridView1.Columns["phone"].Index)
                e.Value = Utils.MaskPhone(e.Value.ToString());

            // Подсветка неактивных
            if (dataGridView1.Columns["is_active"] != null && e.ColumnIndex == dataGridView1.Columns["is_active"].Index)
            {
                if (e.Value.ToString() == "0" || e.Value.ToString() == "False")
                    e.CellStyle.BackColor = Color.LightCoral;
            }
        }

        private void UpdatePageButtons()
        {
            int totalPages = (int)Math.Ceiling((double)totalRecords / pageSize);
            if (totalPages == 0) totalPages = 1;

            label1.Text = $"Всего записей: {totalRecords} | Стр. {currentPage} из {totalPages}";

            btnPrev.Enabled = currentPage > 1;
            btnNext.Enabled = currentPage < totalPages;
        }

        private void buttonExit_Click(object sender, EventArgs e)
        {
            AdminForm admin = new AdminForm();
            admin.Show();
            this.Close();
        }

        private void buttonAdd_Click(object sender, EventArgs e)
        {
            // Передаем тип "User"
            if (new CreateForm("User").ShowDialog() == DialogResult.OK)
            {
                currentPage = 1;
                LoadUsers();
            }
        }

        private void buttonEdit_Click(object sender, EventArgs e)
        {
            if (dataGridView1.SelectedRows.Count > 0)
            {
                int id = Convert.ToInt32(dataGridView1.SelectedRows[0].Cells["id"].Value);
                // Передаем тип "User" и ID
                if (new InsertForm("User", id).ShowDialog() == DialogResult.OK)
                {
                    LoadUsers();
                }
            }
            else
            {
                MessageBox.Show("Выберите пользователя для редактирования.");
            }
        }

      

        private void dataGridView1_CellContentDoubleClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex >= 0)
            {
                if (dataGridView1.Rows[e.RowIndex].Cells["id"].Value == null) return;

                int id = Convert.ToInt32(dataGridView1.Rows[e.RowIndex].Cells["id"].Value);
                string fullName = dataGridView1.Rows[e.RowIndex].Cells["full_name"].Value.ToString();
                string role = dataGridView1.Rows[e.RowIndex].Cells["role_name"].Value.ToString();

                // Защита: нельзя удалить самого себя (если вы зашли под Админом)
                // Предполагается, что у главного админа ID = 1 (как в твоей БД)
                if (id == 1)
                {
                    MessageBox.Show("Нельзя удалить главного администратора системы!", "Запрещено", MessageBoxButtons.OK, MessageBoxIcon.Stop);
                    return;
                }

                if (MessageBox.Show($"Вы точно хотите удалить пользователя:\n{fullName} (Роль: {role})?",
                                    "Подтверждение удаления", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) == DialogResult.Yes)
                {
                    try
                    {
                        // --- ПРОВЕРКА СВЯЗЕЙ В БД ---

                        // 1. Проверяем, есть ли заказы, где этот пользователь был продавцом
                        DataTable dtOrders = DbHelper.ExecuteQuery($"SELECT COUNT(*) FROM orders WHERE seller_id = {id}");
                        int orderCount = Convert.ToInt32(dtOrders.Rows[0][0]);

                        // 2. Проверяем, есть ли поставки, где этот пользователь был товароведом
                        DataTable dtSupplies = DbHelper.ExecuteQuery($"SELECT COUNT(*) FROM supplies WHERE merchandiser_id = {id}");
                        int supplyCount = Convert.ToInt32(dtSupplies.Rows[0][0]);

                        if (orderCount > 0 || supplyCount > 0)
                        {
                            // Если связи есть, блокируем удаление
                            string errorMsg = $"Невозможно удалить пользователя {fullName}!\n\n";
                            if (orderCount > 0) errorMsg += $"• У него есть оформленные заказы ({orderCount} шт.).\n";
                            if (supplyCount > 0) errorMsg += $"• Он участвовал в поставках ({supplyCount} шт.).\n";
                            errorMsg += "\nВы можете не удалять его, а деактивировать (снять галочку 'Активен' при редактировании).";

                            MessageBox.Show(errorMsg, "Ошибка удаления", MessageBoxButtons.OK, MessageBoxIcon.Error);
                            return; // Прерываем выполнение, удаление не произойдет
                        }

                        // --- УДАЛЕНИЕ ---
                        // Если проверки пройдены и связей нет, удаляем
                        DbHelper.ExecuteNonQuery($"DELETE FROM users WHERE id = {id}");
                        MessageBox.Show("Пользователь успешно удален!", "Успех", MessageBoxButtons.OK, MessageBoxIcon.Information);
                        LoadUsers(); // Обновляем таблицу
                    }
                    catch (Exception ex)
                    {
                        // На случай любых других ошибок БД
                        MessageBox.Show("Ошибка при удалении пользователя:\n" + ex.Message, "Ошибка БД", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }
                }
            }
        }

        private void btnSearch_Click(object sender, EventArgs e)
        {
            searchTerm = txtSearch.Text.Trim();
            currentPage = 1; // Сбрасываем на первую страницу при поиске
            LoadUsers();
        }

        private void cmbPageSize_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (int.TryParse(cmbPageSize.SelectedItem?.ToString(), out int newSize))
            {
                pageSize = newSize;
                currentPage = 1;
                LoadUsers();
            }
        }

        private void btnPrev_Click(object sender, EventArgs e)
        {
            if(currentPage > 1)
            {
                currentPage--;
                LoadUsers();
            }
        }

        private void btnNext_Click(object sender, EventArgs e)
        {
            int totalPages = (int)Math.Ceiling((double)totalRecords / pageSize);
            if (currentPage < totalPages)
            {
                currentPage++;
                LoadUsers();
            }
        }
        private void btnExportCsv_Click(object sender, EventArgs e)
        {
            if (dataGridView1.Rows.Count == 0)
            {
                MessageBox.Show("Нет данных для экспорта!", "Внимание", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            SaveFileDialog sfd = new SaveFileDialog();
            sfd.Filter = "CSV файлы (*.csv)|*.csv";
            sfd.FileName = "Экспорт_" + DateTime.Now.ToString("yyyyMMdd_HHmmss") + ".csv";

            if (sfd.ShowDialog() == DialogResult.OK)
            {
                try
                {
                    using (System.IO.StreamWriter sw = new System.IO.StreamWriter(sfd.FileName, false, System.Text.Encoding.UTF8))
                    {
                        // 1. Записываем заголовки (русские, как на экране)
                        string[] headers = new string[dataGridView1.Columns.Count];
                        for (int i = 0; i < dataGridView1.Columns.Count; i++)
                        {
                            headers[i] = dataGridView1.Columns[i].HeaderText;
                        }
                        sw.WriteLine(string.Join(";", headers));

                        // 2. Записываем данные
                        foreach (DataGridViewRow row in dataGridView1.Rows)
                        {
                            string[] cells = new string[dataGridView1.Columns.Count];
                            for (int i = 0; i < dataGridView1.Columns.Count; i++)
                            {
                                // Если ячейка пустая, пишем пустоту
                                cells[i] = row.Cells[i].Value != null ? row.Cells[i].Value.ToString() : "";

                                // Если в тексте есть точка с запятой, оборачиваем в кавычки (чтобы не съехали колонки)
                                if (cells[i].Contains(";")) cells[i] = $"\"{cells[i]}\"";
                            }
                            sw.WriteLine(string.Join(";", cells));
                        }
                    }
                    MessageBox.Show("Данные успешно экспортированы в CSV!", "Успех", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Ошибка при экспорте: " + ex.Message, "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }
    }
}