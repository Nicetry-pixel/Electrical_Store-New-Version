using System;
using System.Data;
using System.Drawing;
using System.Windows.Forms;

namespace Electrical_Store
{
    public partial class OrderForm : Form
    {
        private int currentPage = 1;
        private int pageSize = 10;
        private int totalRecords = 0;
        private string searchTerm = "";

        public OrderForm()
        {
            InitializeComponent();

            // --- НАСТРОЙКА DataGridView (ПО ВАШИМ ТРЕБОВАНИЯМ) ---
            dataGridView1.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            dataGridView1.MultiSelect = false;
            dataGridView1.ReadOnly = true;
            dataGridView1.AllowUserToAddRows = false;
            dataGridView1.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;

            // Строго заданный шрифт: Verdana, 16, обычный (не жирный)
            Font customFont = new Font("Verdana", 16F, FontStyle.Regular);
            dataGridView1.DefaultCellStyle.Font = customFont;
            dataGridView1.ColumnHeadersDefaultCellStyle.Font = customFont;

            dataGridView1.RowTemplate.Height = 35; // Увеличиваем высоту строки под крупный шрифт

            // --- НАСТРОЙКА ПРАВ ДОСТУПА ---
            ApplyPermissions();

            // --- ПРИВЯЗКА СОБЫТИЙ ---
            // Поиск
            if (btnSearch != null) btnSearch.Click += (s, e) => { searchTerm = txtSearch.Text.Trim(); currentPage = 1; LoadOrders(); };

            // Сортировка
            if (cmbSort != null)
            {
                cmbSort.Items.Clear();
                cmbSort.Items.AddRange(new object[] { "Сначала новые", "Сначала старые", "Сумма (убыв.)", "Сумма (возр.)" });
                cmbSort.SelectedIndex = 0;
                cmbSort.SelectedIndexChanged += (s, e) => { currentPage = 1; LoadOrders(); };
            }

            if (btnResetFilter != null)
            {
                btnResetFilter.Click += (s, e) =>
                {
                    currentPage = 1;
                    LoadOrders();
                    MessageBox.Show("Данные добавлены!", "Информация", MessageBoxButtons.OK, MessageBoxIcon.Information);
                };
            }

            if (btnImportCsv != null)
            {
                btnImportCsv.Click += new EventHandler(this.btnImportCsv_Click);
            }

            // Окно поиска (Enter)
            if (txtSearch != null)
            {
                txtSearch.KeyDown += (s, e) => { if (e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; btnSearch.PerformClick(); } };
            }

            LoadOrders();
        }

        private void btnImportCsv_Click(object sender, EventArgs e)
        {
            SaveFileDialog sfd = new SaveFileDialog();
            sfd.Filter = "CSV файлы (*.csv)|*.csv";
            sfd.FileName = $"Заказы_{DateTime.Now:yyyyMMdd_HHmmss}.csv";

            if (sfd.ShowDialog() == DialogResult.OK)
            {
                try
                {
                    // Запрашиваем ВСЕ данные с учетом текущих фильтров/поиска (без пагинации)
                    string whereClause = string.IsNullOrEmpty(searchTerm)
                        ? " "
                        : $"WHERE o.order_number LIKE '%{searchTerm}%' OR o.customer_name LIKE '%{searchTerm}%'";

                    string query = $@"SELECT o.order_number AS 'Номер', 
                                     o.customer_name AS 'Клиент', 
                                     o.customer_phone AS 'Телефон', 
                                     o.status AS 'Статус', 
                                     o.total_amount AS 'Сумма', 
                                     o.created_at AS 'Дата'
                              FROM orders o 
                              {whereClause} 
                              ORDER BY o.created_at DESC";

                    DataTable dt = DbHelper.ExecuteQuery(query);

                    if (dt.Rows.Count == 0)
                    {
                        MessageBox.Show("Нет данных для экспорта.", "Внимание", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        return;
                    }

                    using (System.IO.StreamWriter sw = new System.IO.StreamWriter(sfd.FileName, false, System.Text.Encoding.UTF8))
                    {
                        // Записываем заголовки
                        string[] headers = new string[dt.Columns.Count];
                        for (int i = 0; i < dt.Columns.Count; i++) headers[i] = dt.Columns[i].ColumnName;
                        sw.WriteLine(string.Join(";", headers));

                        // Записываем строки
                        foreach (DataRow row in dt.Rows)
                        {
                            string[] cells = new string[dt.Columns.Count];
                            for (int i = 0; i < dt.Columns.Count; i++)
                            {
                                cells[i] = row[i].ToString();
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

        // Метод для разграничения прав (Скрываем лишнее у Продавца)
        private void ApplyPermissions()
        {
            // В сессии 1 = Админ, 4 = Продавец (Покупатель)
            if (Session.CurrentUserRoleId == 4 || Session.CurrentUserRoleId == 3)
            {
                if (btnImportCsv != null) btnImportCsv.Visible = false;
                if (btnResetFilter != null) btnResetFilter.Visible = false;
                // Если есть кнопка удаления, скрываем её, но у нас удаление по двойному клику
            }
        }

        private void LoadOrders()
        {
            try
            {
                // 1. Поиск
                string whereClause = string.IsNullOrEmpty(searchTerm)
                    ? " "
                    : $"WHERE o.order_number LIKE '%{searchTerm}%' OR o.customer_name LIKE '%{searchTerm}%'";

                // 2. Сортировка
                string orderBy = "ORDER BY o.created_at DESC";
                try
                {
                    if (cmbSort.SelectedIndex == 1) orderBy = "ORDER BY o.created_at ASC";
                    if (cmbSort.SelectedIndex == 2) orderBy = "ORDER BY o.total_amount DESC";
                    if (cmbSort.SelectedIndex == 3) orderBy = "ORDER BY o.total_amount ASC";
                }
                catch { }

                // 3. Подсчет
                DataTable dtCount = DbHelper.ExecuteQuery($"SELECT COUNT(*) FROM orders o {whereClause}");
                totalRecords = Convert.ToInt32(dtCount.Rows[0][0]);

                // 4. Выгрузка данных
                int offset = (currentPage - 1) * pageSize;
                string query = $@"SELECT o.id, o.order_number, o.customer_name, o.customer_phone, 
                                         o.status, o.total_amount, u.full_name as seller_name 
                                  FROM orders o 
                                  LEFT JOIN users u ON o.seller_id = u.id 
                                  {whereClause}
                                  {orderBy}
                                  LIMIT {pageSize} OFFSET {offset}";

                DataTable dt = DbHelper.ExecuteQuery(query);
                dataGridView1.DataSource = dt;

                // 5. Настройка заголовков
                if (dataGridView1.Columns["id"] != null) dataGridView1.Columns["id"].Visible = false;
                if (dataGridView1.Columns["order_number"] != null) dataGridView1.Columns["order_number"].HeaderText = "Номер";
                if (dataGridView1.Columns["customer_name"] != null) dataGridView1.Columns["customer_name"].HeaderText = "Клиент";
                if (dataGridView1.Columns["customer_phone"] != null) dataGridView1.Columns["customer_phone"].HeaderText = "Телефон";
                if (dataGridView1.Columns["status"] != null) dataGridView1.Columns["status"].HeaderText = "Статус";
                if (dataGridView1.Columns["total_amount"] != null) dataGridView1.Columns["total_amount"].HeaderText = "Сумма";
                if (dataGridView1.Columns["seller_name"] != null) dataGridView1.Columns["seller_name"].HeaderText = "Продавец";

                // Маскировка
                dataGridView1.CellFormatting -= DataGridView1_CellFormatting;
                dataGridView1.CellFormatting += DataGridView1_CellFormatting;

                // Применение цветов
                ApplyRowColors();

                UpdatePageButtons();
            }
            catch (Exception ex) { MessageBox.Show("Ошибка загрузки: " + ex.Message, "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error); }
        }

        private void DataGridView1_CellFormatting(object sender, DataGridViewCellFormattingEventArgs e)
        {
            if (e.ColumnIndex < 0 || e.Value == null || dataGridView1.Columns.Count == 0) return;
            if (dataGridView1.Columns["customer_name"] != null && e.ColumnIndex == dataGridView1.Columns["customer_name"].Index)
                e.Value = Utils.MaskName(e.Value.ToString());
            if (dataGridView1.Columns["customer_phone"] != null && e.ColumnIndex == dataGridView1.Columns["customer_phone"].Index)
                e.Value = Utils.MaskPhone(e.Value.ToString());
        }

        private void ApplyRowColors()
        {
            foreach (DataGridViewRow row in dataGridView1.Rows)
            {
                if (row.Cells["status"].Value == null) continue;
                string status = row.Cells["status"].Value.ToString();
                switch (status)
                {
                    case "new": case "processing": row.DefaultCellStyle.BackColor = Color.LightGreen; break;
                    case "shipped": row.DefaultCellStyle.BackColor = Color.Khaki; break;
                    case "cancelled": row.DefaultCellStyle.BackColor = Color.LightCoral; break;
                    case "delivered": row.DefaultCellStyle.BackColor = Color.White; break;
                }
            }
        }

        private void UpdatePageButtons()
        {
            int totalPages = (int)Math.Ceiling((double)totalRecords / pageSize);
            if (totalPages == 0) totalPages = 1;
            if (label1 != null) label1.Text = $"Всего записей: {totalRecords} | Стр. {currentPage} из {totalPages}";
        }

        // --- ОБРАБОТЧИКИ КНОПОК ---
        private void btnPrev_Click(object sender, EventArgs e) { if (currentPage > 1) { currentPage--; LoadOrders(); } }
        private void btnNext_Click(object sender, EventArgs e) { if (currentPage < (int)Math.Ceiling((double)totalRecords / pageSize)) { currentPage++; LoadOrders(); } }

        private void btnAdd_Click(object sender, EventArgs e)
        {
            if (new CreateForm("Order").ShowDialog() == DialogResult.OK) { currentPage = 1; LoadOrders(); }
        }

        private void btnEdit_Click(object sender, EventArgs e)
        {
            if (dataGridView1.SelectedRows.Count > 0 && dataGridView1.SelectedRows[0].Cells["id"] != null)
            {
                string status = dataGridView1.SelectedRows[0].Cells["status"].Value.ToString();
                if (status == "delivered" || status == "cancelled")
                {
                    MessageBox.Show("Завершенный заказ нельзя редактировать!", "Внимание", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
                int id = Convert.ToInt32(dataGridView1.SelectedRows[0].Cells["id"].Value);
                if (new InsertForm("Order", id).ShowDialog() == DialogResult.OK) LoadOrders();
            }
            else MessageBox.Show("Выберите заказ.", "Внимание", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }

        private void btnExit_Click(object sender, EventArgs e)
        {
            if (Session.CurrentUserRoleId == 1) { new AdminForm().Show(); }
            else { new BuyerForm().Show(); }
            this.Close();
        }

        // --- ДВОЙНОЙ КЛИК (УДАЛЕНИЕ) ---
        private void dataGridView1_CellContentDoubleClick(object sender, DataGridViewCellEventArgs e)
        {
            // Удаление доступно только Админу (role 1) или Менеджеру (role 5)
            if (Session.CurrentUserRoleId != 1 && Session.CurrentUserRoleId != 5) return;

            if (e.RowIndex >= 0 && dataGridView1.Rows[e.RowIndex].Cells["id"].Value != null)
            {
                string status = dataGridView1.Rows[e.RowIndex].Cells["status"].Value.ToString();
                if (status == "delivered" || status == "cancelled")
                {
                    MessageBox.Show("Этот заказ завершен или отменен. Удаление запрещено!", "Внимание", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                int id = Convert.ToInt32(dataGridView1.Rows[e.RowIndex].Cells["id"].Value);
                string orderNum = dataGridView1.Rows[e.RowIndex].Cells["order_number"].Value.ToString();

                if (MessageBox.Show($"Удалить заказ №{orderNum}?", "Подтверждение", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) == DialogResult.Yes)
                {
                    try
                    {
                        DbHelper.ExecuteNonQuery($"DELETE FROM orders WHERE id = {id}");
                        LoadOrders();
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show("Ошибка удаления: " + ex.Message);
                    }
                }
            }
        }

        // --- ОТЧЕТ В EXCEL ---
        private void btnReportExcel_Click(object sender, EventArgs e)
        {
            SaveFileDialog sfd = new SaveFileDialog();
            sfd.Filter = "Excel файлы (*.xlsx)|*.xlsx";
            sfd.FileName = $"Отчет_Заказы_{DateTime.Now:yyyyMMdd}.xlsx";
            if (sfd.ShowDialog() != DialogResult.OK) return;

            try
            {
                string query = @"SELECT o.order_number AS 'Номер заказа', 
                                o.customer_name AS 'Клиент', 
                                o.status AS 'Статус', 
                                o.total_amount AS 'Сумма', 
                                o.created_at AS 'Дата'
                         FROM orders o ORDER BY o.created_at DESC";
                DataTable dt = DbHelper.ExecuteQuery(query);

                if (dt.Rows.Count == 0) { MessageBox.Show("Нет данных."); return; }

                dynamic excelApp = null;
                dynamic workbook = null;
                dynamic worksheet = null;

                try
                {
                    excelApp = Activator.CreateInstance(Type.GetTypeFromProgID("Excel.Application"));
                    excelApp.Visible = false; // СКРЫВАЕМ EXCEL, чтобы пользователь не закрыл его случайно
                    workbook = excelApp.Workbooks.Add();
                    worksheet = workbook.Sheets[1];

                    worksheet.Cells[1, 1] = "Отчет по заказам";
                    worksheet.Cells[1, 1].Font.Bold = true;
                    worksheet.Cells[1, 1].Font.Size = 14;

                    for (int i = 0; i < dt.Columns.Count; i++)
                    {
                        worksheet.Cells[3, i + 1] = dt.Columns[i].ColumnName;
                        worksheet.Cells[3, i + 1].Font.Bold = true;
                    }

                    int rowIndex = 4;
                    foreach (DataRow row in dt.Rows)
                    {
                        for (int i = 0; i < dt.Columns.Count; i++)
                            worksheet.Cells[rowIndex, i + 1] = row[i].ToString();
                        rowIndex++;
                    }

                    worksheet.Columns.AutoFit();
                    workbook.SaveAs(sfd.FileName);

                    // --- ПРИНУДИТЕЛЬНО ЗАКРЫВАЕМ EXCEL ---
                    workbook.Close(false);
                    excelApp.Quit();
                    // -------------------------------------

                    MessageBox.Show("Отчет успешно создан! Файл будет открыт.", "Успех", MessageBoxButtons.OK, MessageBoxIcon.Information);

                    // Открываем сохраненный файл в Excel
                    System.Diagnostics.Process.Start(sfd.FileName);
                    this.Show();
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Ошибка Excel: " + ex.Message, "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
                finally
                {
                    // Безопасное освобождение ресурсов
                    //try { if (worksheet != null) System.Runtime.InteropServices.Marshal.ReleaseComObject(worksheet); } catch { }
                   // try { if (workbook != null) System.Runtime.InteropServices.Marshal.ReleaseComObject(workbook); } catch { }
                   // try { if (excelApp != null) System.Runtime.InteropServices.Marshal.ReleaseComObject(excelApp); } catch { }

                    // Принудительная сборка мусора для очистки COM-объектов
                    GC.Collect();
                    GC.WaitForPendingFinalizers();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка БД: " + ex.Message, "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }
}