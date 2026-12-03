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

            // Настройка таблицы (пункт 16 ТЗ - условное форматирование будет ниже)
            dataGridView1.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            dataGridView1.MultiSelect = false;
            dataGridView1.ReadOnly = true;
            dataGridView1.AllowUserToAddRows = false;
            dataGridView1.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;

            Font customFont = new Font("Verdana", 12F, FontStyle.Regular);
            dataGridView1.DefaultCellStyle.Font = customFont;
            dataGridView1.ColumnHeadersDefaultCellStyle.Font = customFont;

            // --- РАЗГРАНИЧЕНИЕ ПРАВ (Пункт 18 ТЗ) ---
            if (Session.CurrentUserRoleId == 4 || Session.CurrentUserRoleId == 3)
            {
                if (btnExportCsv != null) btnExportCsv.Visible = false;
                if (btnResetFilter != null) btnResetFilter.Visible = false;
                // По ТЗ продавец может добавить, изменить, отчет и выйти. 
                // Удаление (двойной клик) мы заблокируем в самом методе.
            }

            // Поиск
            if (btnSearch != null) btnSearch.Click += (s, e) => { searchTerm = txtSearch.Text.Trim(); currentPage = 1; LoadOrders(); };

            // Сортировка и Фильтр
            if (cmbSort != null)
            {
                cmbSort.Items.Clear();
                cmbSort.Items.AddRange(new object[] { "Все заказы", "new", "processing", "shipped", "delivered", "cancelled" });
                cmbSort.SelectedIndex = 0;
                cmbSort.SelectedIndexChanged += (s, e) => { currentPage = 1; LoadOrders(); };
            }

            if (btnResetFilter != null)
                btnResetFilter.Click += (s, e) => { cmbSort.SelectedIndex = 0; txtSearch.Clear(); currentPage = 1; LoadOrders(); };

            // Кнопки пагинации
            //if (button1 != null) button1.Click += (s, e) => { if (currentPage > 1) { currentPage--; LoadOrders(); } };
            //if (button1 != null) button1.Click += (s, e) => { if (currentPage < (int)Math.Ceiling((double)totalRecords / pageSize)) { currentPage++; LoadOrders(); } };

            LoadOrders();
        }

        private void LoadOrders()
        {
            try
            {
                string whereClause = "";
                if (!string.IsNullOrEmpty(searchTerm))
                    whereClause += $"AND (o.order_number LIKE '%{searchTerm}%' OR o.customer_name LIKE '%{searchTerm}%') ";

                if (cmbSort.SelectedIndex > 0)
                    whereClause += $"AND (o.status = '{cmbSort.Text}') ";

                if (!string.IsNullOrEmpty(whereClause))
                    whereClause = "WHERE " + whereClause.Substring(4);

                DataTable dtCount = DbHelper.ExecuteQuery($"SELECT COUNT(*) FROM orders o {whereClause}");
                totalRecords = Convert.ToInt32(dtCount.Rows[0][0]);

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

                // Пункт 18 ТЗ: Маскировка персональных данных
                dataGridView1.CellFormatting -= DataGridView1_CellFormatting;
                dataGridView1.CellFormatting += DataGridView1_CellFormatting;

                // Пункт 16 ТЗ: Условное форматирование (Цвета)
                ApplyRowColors();

                if (label1 != null) label1.Text = $"Всего записей: {totalRecords} | Стр. {currentPage} из {(int)Math.Ceiling((double)totalRecords / pageSize)}";
            }
            catch (Exception ex) { MessageBox.Show("Ошибка загрузки: " + ex.Message); }
        }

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

        private void DataGridView1_CellFormatting(object sender, DataGridViewCellFormattingEventArgs e)
        {
            if (e.ColumnIndex < 0 || e.Value == null || dataGridView1.Columns.Count == 0) return;
            if (dataGridView1.Columns["customer_name"] != null && e.ColumnIndex == dataGridView1.Columns["customer_name"].Index)
                e.Value = Utils.MaskName(e.Value.ToString());
            if (dataGridView1.Columns["customer_phone"] != null && e.ColumnIndex == dataGridView1.Columns["customer_phone"].Index)
                e.Value = Utils.MaskPhone(e.Value.ToString());
        }

        private void btnAdd_Click(object sender, EventArgs e)
        {
            if (new CreateForm("Order").ShowDialog() == DialogResult.OK) { currentPage = 1; LoadOrders(); }
        }

        private void btnEdit_Click(object sender, EventArgs e)
        {
            if (dataGridView1.SelectedRows.Count > 0)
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
        }

        private void btnExit_Click(object sender, EventArgs e)
        {
            if (Session.CurrentUserRoleId == 1 || Session.CurrentUserRoleId == 5) new AdminForm().Show();
            else if (Session.CurrentUserRoleId == 2) new MechendaizerForm().Show();
            else new BuyerForm().Show();
            this.Close();
        }

        private void dataGridView1_CellContentDoubleClick(object sender, DataGridViewCellEventArgs e)
        {
            // Удалять может только Админ (Пункт 1 файла ТЗ)
            if (Session.CurrentUserRoleId != 1 && Session.CurrentUserRoleId != 5) return;

            if (e.RowIndex >= 0 && dataGridView1.Rows[e.RowIndex].Cells["id"].Value != null)
            {
                string status = dataGridView1.Rows[e.RowIndex].Cells["status"].Value.ToString();
                if (status == "delivered" || status == "cancelled") return;

                int id = Convert.ToInt32(dataGridView1.Rows[e.RowIndex].Cells["id"].Value);
                if (MessageBox.Show("Удалить заказ?", "Подтверждение", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) == DialogResult.Yes)
                {
                    try { DbHelper.ExecuteNonQuery($"DELETE FROM orders WHERE id = {id}"); LoadOrders(); }
                    catch (Exception ex) { MessageBox.Show("Ошибка удаления: " + ex.Message); }
                }
            }
        }

        private void btnExportCsv_Click(object sender, EventArgs e)
        {
            if (dataGridView1.Rows.Count == 0) { MessageBox.Show("Нет данных."); return; }

            SaveFileDialog sfd = new SaveFileDialog();
            sfd.Filter = "CSV файлы (*.csv)|*.csv";
            sfd.FileName = $"Заказы_{DateTime.Now:yyyyMMdd}.csv";

            if (sfd.ShowDialog() == DialogResult.OK)
            {
                try
                {
                    using (System.IO.StreamWriter sw = new System.IO.StreamWriter(sfd.FileName, false, System.Text.Encoding.UTF8))
                    {
                        string[] headers = new string[dataGridView1.Columns.Count];
                        for (int i = 0; i < dataGridView1.Columns.Count; i++) headers[i] = dataGridView1.Columns[i].HeaderText;
                        sw.WriteLine(string.Join(";", headers));

                        foreach (DataGridViewRow row in dataGridView1.Rows)
                        {
                            string[] cells = new string[dataGridView1.Columns.Count];
                            for (int i = 0; i < dataGridView1.Columns.Count; i++)
                            {
                                cells[i] = row.Cells[i].Value != null ? row.Cells[i].Value.ToString() : "";
                                if (cells[i].Contains(";")) cells[i] = $"\"{cells[i]}\"";
                            }
                            sw.WriteLine(string.Join(";", cells));
                        }
                    }
                    MessageBox.Show("Экспорт завершен!", "Успех", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                catch (Exception ex) { MessageBox.Show("Ошибка экспорта: " + ex.Message); }
            }
        }

        private void btnReportExcel_Click(object sender, EventArgs e)
        {
            SaveFileDialog sfd = new SaveFileDialog();
            sfd.Filter = "Excel файлы (*.xlsx)|*.xlsx";
            sfd.FileName = $"Отчет_Заказы_{DateTime.Now:yyyyMMdd}.xlsx";
            if (sfd.ShowDialog() != DialogResult.OK) return;

            try
            {
                DataTable dt = DbHelper.ExecuteQuery("SELECT order_number, customer_name, status, total_amount, created_at FROM orders");
                if (dt.Rows.Count == 0) return;

                dynamic excelApp = null; dynamic workbook = null; dynamic worksheet = null;
                try
                {
                    excelApp = Activator.CreateInstance(Type.GetTypeFromProgID("Excel.Application"));
                    excelApp.Visible = false; // Скрываем Excel от пользователя
                    workbook = excelApp.Workbooks.Add();
                    worksheet = workbook.Sheets[1];

                    worksheet.Cells[1, 1] = "Отчет по заказам";
                    worksheet.Cells[1, 1].Font.Bold = true;

                    for (int i = 0; i < dt.Columns.Count; i++) worksheet.Cells[3, i + 1] = dt.Columns[i].ColumnName;

                    int rowIndex = 4;
                    foreach (DataRow row in dt.Rows)
                    {
                        for (int i = 0; i < dt.Columns.Count; i++) worksheet.Cells[rowIndex, i + 1] = row[i].ToString();
                        rowIndex++;
                    }

                    worksheet.Columns.AutoFit();
                    workbook.SaveAs(sfd.FileName);
                    workbook.Close(false);
                    excelApp.Quit();

                    MessageBox.Show("Отчет сохранен!", "Успех", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    System.Diagnostics.Process.Start(sfd.FileName);
                }
                finally
                {
                    try { if (workbook != null) System.Runtime.InteropServices.Marshal.ReleaseComObject(workbook); } catch { }
                    try { if (excelApp != null) System.Runtime.InteropServices.Marshal.ReleaseComObject(excelApp); } catch { }
                    GC.Collect();
                }
            }
            catch (Exception ex) { MessageBox.Show("Ошибка Excel: " + ex.Message); }
        }
    }
}