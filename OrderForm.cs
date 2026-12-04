using System;
using System.Data;
using System.Drawing;
using System.IO;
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
            this.FormClosing += OrderForm_FormClosing;

            if (Session.CurrentUserRoleId == 4 || Session.CurrentUserRoleId == 3)
            {
                if (btnExportCsv != null) btnExportCsv.Visible = false;
                if (btnImportCsv != null) btnImportCsv.Visible = false;
                if (btnResetFilter != null) btnResetFilter.Visible = false;
            }

            this.txtSearch.TextChanged += (s, e) =>
            {
                searchTerm = txtSearch.Text.Trim();
                currentPage = 1;
                LoadOrders();
            };

            if (cmbFilter != null)
                cmbFilter.SelectedIndexChanged += (s, e) => { currentPage = 1; LoadOrders(); };

            if (btnResetFilter != null)
                btnResetFilter.Click += (s, e) => { cmbFilter.SelectedIndex = 0; txtSearch.Clear(); currentPage = 1; LoadOrders(); };

            if (btnPrev != null)
                btnPrev.Click += (s, e) => { if (currentPage > 1) { currentPage--; LoadOrders(); } };

            if (btnNext != null)
                btnNext.Click += (s, e) => { if (currentPage < (int)Math.Ceiling((double)totalRecords / pageSize)) { currentPage++; LoadOrders(); } };

            try { this.btnExportCsv.Click += new EventHandler(this.btnExportCsv_Click); } catch { }
            try { this.btnImportCsv.Click += new EventHandler(this.btnImportCsv_Click); } catch { }
            try { this.btnReportExcel.Click += new EventHandler(this.btnReportExcel_Click); } catch { }

            LoadOrders();
        }

        /// <summary>
        /// Обеспечивает корректный возврат в главное меню при закрытии формы через крестик.
        /// </summary>
        private void OrderForm_FormClosing(object sender, FormClosingEventArgs e)
        {
            if (e.CloseReason == CloseReason.UserClosing)
            {
                NavigateBackToMenu();
            }
        }

        /// <summary>
        /// Выполняет навигацию назад в главное меню в зависимости от роли пользователя.
        /// </summary>
        private void NavigateBackToMenu()
        {
            if (Session.CurrentUserRoleId == 1 || Session.CurrentUserRoleId == 5) new AdminForm().Show();
            else if (Session.CurrentUserRoleId == 2) new MechendaizerForm().Show();
            else new BuyerForm().Show();
            this.Hide();
        }

        /// <summary>
        /// Загружает список заказов с учетом поиска, фильтра и пагинации, применяя форматирование и маскировку данных.
        /// </summary>
        private void LoadOrders()
        {
            try
            {
                string whereClause = "";
                if (!string.IsNullOrEmpty(searchTerm))
                    whereClause += $"AND (o.order_number LIKE '%{searchTerm}%' OR o.customer_name LIKE '%{searchTerm}%') ";

                if (cmbFilter != null && cmbFilter.SelectedIndex > 0)
                    whereClause += $"AND (o.status = '{cmbFilter.Text}') ";

                if (!string.IsNullOrEmpty(whereClause))
                    whereClause = "WHERE " + whereClause.Substring(4);

                string orderBy = "ORDER BY o.created_at DESC";
                if (cmbSort != null && cmbSort.SelectedIndex == 1) orderBy = "ORDER BY o.total_amount DESC";
                else if (cmbSort != null && cmbSort.SelectedIndex == 2) orderBy = "ORDER BY o.total_amount ASC";

                int offset = (currentPage - 1) * pageSize;
                string query = $@"SELECT o.id, o.order_number, o.customer_name, o.customer_phone, 
                                         o.status, o.total_amount, u.full_name as seller_name 
                                  FROM orders o 
                                  LEFT JOIN users u ON o.seller_id = u.id 
                                  {whereClause}
                                  ORDER BY o.created_at DESC
                                  LIMIT {pageSize} OFFSET {offset}";

                dataGridView1.DataSource = DbHelper.ExecuteQuery(query);

                if (dataGridView1.Columns["id"] != null) dataGridView1.Columns["id"].Visible = false;
                if (dataGridView1.Columns["order_number"] != null) dataGridView1.Columns["order_number"].HeaderText = "Номер";
                if (dataGridView1.Columns["customer_name"] != null) dataGridView1.Columns["customer_name"].HeaderText = "Клиент";
                if (dataGridView1.Columns["customer_phone"] != null) dataGridView1.Columns["customer_phone"].HeaderText = "Телефон";
                if (dataGridView1.Columns["status"] != null) dataGridView1.Columns["status"].HeaderText = "Статус";
                if (dataGridView1.Columns["total_amount"] != null) dataGridView1.Columns["total_amount"].HeaderText = "Сумма";
                if (dataGridView1.Columns["seller_name"] != null) dataGridView1.Columns["seller_name"].HeaderText = "Продавец";

                dataGridView1.CellFormatting -= DataGridView1_CellFormatting;
                dataGridView1.CellFormatting += DataGridView1_CellFormatting;

                ApplyRowColors();

                if (label1 != null) label1.Text = $"Всего записей: {totalRecords} | Стр. {currentPage} из {Math.Max(1, (int)Math.Ceiling((double)totalRecords / pageSize))}";
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка при загрузке заказов: " + ex.Message, "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        /// <summary>
        /// Применяет цветовое выделение строк в зависимости от статуса заказа.
        /// </summary>
        private void ApplyRowColors()
        {
            foreach (DataGridViewRow row in dataGridView1.Rows)
            {
                if (row.Cells["status"].Value == null) continue;
                string status = row.Cells["status"].Value.ToString();

                if (status == "new" || status == "processing") row.DefaultCellStyle.BackColor = Color.LightGreen;
                else if (status == "shipped") row.DefaultCellStyle.BackColor = Color.Khaki;
                else if (status == "cancelled") row.DefaultCellStyle.BackColor = Color.LightCoral;
                else row.DefaultCellStyle.BackColor = Color.White;
            }
        }

        /// <summary>
        /// Маскирует персональные данные (ФИО и телефон) при отображении в таблице.
        /// </summary>
        private void DataGridView1_CellFormatting(object sender, DataGridViewCellFormattingEventArgs e)
        {
            if (e.ColumnIndex < 0 || e.Value == null || dataGridView1.Columns.Count == 0) return;

            if (dataGridView1.Columns["customer_name"] != null && e.ColumnIndex == dataGridView1.Columns["customer_name"].Index)
                e.Value = Utils.MaskName(e.Value.ToString());

            if (dataGridView1.Columns["customer_phone"] != null && e.ColumnIndex == dataGridView1.Columns["customer_phone"].Index)
                e.Value = Utils.MaskPhone(e.Value.ToString());
        }

        /// <summary>
        /// Открывает форму добавления нового заказа.
        /// </summary>
        private void btnAdd_Click(object sender, EventArgs e)
        {
            if (new CreateForm("Order").ShowDialog() == DialogResult.OK) { currentPage = 1; LoadOrders(); }
        }

        /// <summary>
        /// Открывает форму редактирования заказа, если он не завершен и не отменен.
        /// </summary>
        private void btnEdit_Click(object sender, EventArgs e)
        {
            if (dataGridView1.SelectedRows.Count > 0)
            {
                string status = dataGridView1.SelectedRows[0].Cells["status"].Value.ToString();
                if (status == "delivered" || status == "cancelled")
                {
                    MessageBox.Show("Завершенный или отмененный заказ нельзя редактировать!", "Внимание", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                int id = Convert.ToInt32(dataGridView1.SelectedRows[0].Cells["id"].Value);
                if (new InsertForm("Order", id).ShowDialog() == DialogResult.OK) LoadOrders();
            }
        }

        /// <summary>
        /// Возвращает в главное меню при нажатии на кнопку "Выход".
        /// </summary>
        private void btnExit_Click(object sender, EventArgs e)
        {
            NavigateBackToMenu();
        }

        /// <summary>
        /// Экспортирует данные из таблицы в CSV-файл и выводит путь к сохраненному файлу.
        /// </summary>
        private void btnExportCsv_Click(object sender, EventArgs e)
        {
            if (dataGridView1.Rows.Count == 0)
            {
                MessageBox.Show("Нет данных для экспорта.", "Внимание", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            SaveFileDialog sfd = new SaveFileDialog { Filter = "CSV|*.csv", FileName = $"Orders_{DateTime.Now:yyyyMMdd}.csv" };
            if (sfd.ShowDialog() == DialogResult.OK)
            {
                try
                {
                    using (StreamWriter sw = new StreamWriter(sfd.FileName, false, System.Text.Encoding.UTF8))
                    {
                        for (int i = 0; i < dataGridView1.Columns.Count; i++)
                            sw.Write(dataGridView1.Columns[i].HeaderText + (i == dataGridView1.Columns.Count - 1 ? "" : ";"));
                        sw.WriteLine();

                        foreach (DataGridViewRow row in dataGridView1.Rows)
                        {
                            for (int i = 0; i < dataGridView1.Columns.Count; i++)
                                sw.Write((row.Cells[i].Value?.ToString() ?? "") + (i == dataGridView1.Columns.Count - 1 ? "" : ";"));
                            sw.WriteLine();
                        }
                    }
                    MessageBox.Show($"Файл успешно сохранен по пути:\n{sfd.FileName}", "Экспорт завершен", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                catch (Exception ex) { MessageBox.Show("Ошибка экспорта: " + ex.Message); }
            }
        }

        /// <summary>
        /// Импортирует данные о заказах из CSV-файла (доступно только Администратору).
        /// </summary>
        private void btnImportCsv_Click(object sender, EventArgs e)
        {
            OpenFileDialog ofd = new OpenFileDialog { Filter = "CSV|*.csv" };
            if (ofd.ShowDialog() == DialogResult.OK)
            {
                try
                {
                    string[] lines = File.ReadAllLines(ofd.FileName);
                    int successCount = 0;

                    for (int i = 1; i < lines.Length; i++)
                    {
                        string[] parts = lines[i].Split(';');
                        if (parts.Length >= 4)
                        {
                            string query = $@"INSERT INTO orders (order_number, customer_name, status, total_amount, seller_id) 
                                              VALUES ('{parts[0]}', '{parts[1]}', '{parts[2]}', {parts[3].Replace(',', '.')}, 1)";
                            DbHelper.ExecuteNonQuery(query);
                            successCount++;
                        }
                    }
                    MessageBox.Show($"Успешно импортировано {successCount} записей.", "Импорт завершен", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    LoadOrders();
                }
                catch (Exception ex) { MessageBox.Show("Ошибка импорта: " + ex.Message); }
            }
        }

        /// <summary>
        /// Формирует отчет в Excel, сохраняет его на диск и выводит путь к файлу без открытия самой программы Excel.
        /// </summary>
        private void btnReportExcel_Click(object sender, EventArgs e)
        {
            SaveFileDialog sfd = new SaveFileDialog { Filter = "Excel|*.xlsx", FileName = $"Report_{DateTime.Now:yyyyMMdd}.xlsx" };
            if (sfd.ShowDialog() != DialogResult.OK) return;

            try
            {
                DataTable dt = DbHelper.ExecuteQuery("SELECT order_number, customer_name, status, total_amount FROM orders");
                if (dt.Rows.Count == 0)
                {
                    MessageBox.Show("Нет данных для отчета.");
                    return;
                }

                dynamic excelApp = null; dynamic workbook = null; dynamic worksheet = null;
                try
                {
                    excelApp = Activator.CreateInstance(Type.GetTypeFromProgID("Excel.Application"));
                    excelApp.Visible = false;
                    workbook = excelApp.Workbooks.Add();
                    worksheet = workbook.Sheets[1];

                    worksheet.Cells[1, 1] = "Отчет по заказам";
                    worksheet.Cells[1, 1].Font.Bold = true;

                    for (int i = 0; i < dt.Columns.Count; i++)
                        worksheet.Cells[3, i + 1] = dt.Columns[i].ColumnName;

                    int r = 4;
                    foreach (DataRow row in dt.Rows)
                    {
                        for (int i = 0; i < dt.Columns.Count; i++)
                            worksheet.Cells[r, i + 1] = row[i].ToString();
                        r++;
                    }

                    worksheet.Columns.AutoFit();
                    workbook.SaveAs(sfd.FileName);
                    workbook.Close(false);
                    excelApp.Quit();

                    MessageBox.Show($"Отчет успешно сохранен по пути:\n{sfd.FileName}", "Успех", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                finally
                {
                    try { if (workbook != null) System.Runtime.InteropServices.Marshal.ReleaseComObject(workbook); } catch { }
                    try { if (excelApp != null) System.Runtime.InteropServices.Marshal.ReleaseComObject(excelApp); } catch { }
                    GC.Collect();
                    GC.WaitForPendingFinalizers();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка при формировании отчета Excel: " + ex.Message, "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }
}