using System;
using System.Data;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace Electrical_Store
{
    public partial class StockForm : Form
    {
        private int currentPage = 1;
        private int pageSize = 10;
        private int totalRecords = 0;
        private string searchTerm = "";

        public StockForm()
        {
            InitializeComponent();
            this.FormClosing += StockForm_FormClosing;

            if (Session.CurrentUserRoleId != 1 && Session.CurrentUserRoleId != 5)
            {
                if (btnExportCsv != null) btnExportCsv.Visible = false;
                if (btnImportCsv != null) btnImportCsv.Visible = false;
            }

            if (btnImportCsv != null && Session.CurrentUserRoleId != 1)
            {
                btnImportCsv.Visible = false;
            }

            this.txtSearch.TextChanged += (s, e) =>
            {
                searchTerm = txtSearch.Text.Trim();
                currentPage = 1;
                LoadStock();
            };

            if (buttonPrev != null) buttonPrev.Click += (s, e) => { if (currentPage > 1) { currentPage--; LoadStock(); } };
            if (buttonNext != null) buttonNext.Click += (s, e) => { if (currentPage < (int)Math.Ceiling((double)totalRecords / pageSize)) { currentPage++; LoadStock(); } };

            try { this.btnExportCsv.Click += new EventHandler(this.btnExportCsv_Click); } catch { }
            try { this.btnImportCsv.Click += new EventHandler(this.btnImportCsv_Click); } catch { }
            try { this.btnReportExcel.Click += new EventHandler(this.btnReportExcel_Click); } catch { }

            LoadStock();
        }

        /// <summary>
        /// Обеспечивает корректный возврат в меню при закрытии формы через крестик.
        /// </summary>
        private void StockForm_FormClosing(object sender, FormClosingEventArgs e)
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
        /// Загружает данные об остатках на складе с учетом поиска и пагинации.
        /// </summary>
        private void LoadStock()
        {
            try
            {
                string whereClause = string.IsNullOrEmpty(searchTerm) ? "" : $"WHERE p.name LIKE '%{searchTerm}%' OR s.location LIKE '%{searchTerm}%'";

                DataTable dtCount = DbHelper.ExecuteQuery($"SELECT COUNT(*) FROM stock s JOIN products p ON s.product_id = p.id {whereClause}");
                totalRecords = Convert.ToInt32(dtCount.Rows[0][0]);

                int offset = (currentPage - 1) * pageSize;
                string query = $@"SELECT s.id, p.name as product_name, s.quantity, 
                                         s.reserved_quantity, s.min_stock_level, s.location 
                                  FROM stock s 
                                  JOIN products p ON s.product_id = p.id 
                                  {whereClause}
                                  ORDER BY p.name ASC
                                  LIMIT {pageSize} OFFSET {offset}";

                dataGridView1.DataSource = DbHelper.ExecuteQuery(query);

                if (dataGridView1.Columns["id"] != null) dataGridView1.Columns["id"].Visible = false;
                if (dataGridView1.Columns["product_name"] != null) dataGridView1.Columns["product_name"].HeaderText = "Товар";
                if (dataGridView1.Columns["quantity"] != null) dataGridView1.Columns["quantity"].HeaderText = "Количество";
                if (dataGridView1.Columns["reserved_quantity"] != null) dataGridView1.Columns["reserved_quantity"].HeaderText = "В резерве";
                if (dataGridView1.Columns["min_stock_level"] != null) dataGridView1.Columns["min_stock_level"].HeaderText = "Мин. остаток";
                if (dataGridView1.Columns["location"] != null) dataGridView1.Columns["location"].HeaderText = "Место (ячейка)";

                if (label1 != null) label1.Text = $"Общее количество записей: {totalRecords}";
                if (label2 != null) label2.Text = $"{currentPage} / {Math.Max(1, (int)Math.Ceiling((double)totalRecords / pageSize))}";
                string orderBy = "ORDER BY p.name ASC"; 
                if (cmbSort != null)
                {
                    if (cmbSort.SelectedIndex == 1) orderBy = "ORDER BY p.name DESC";
                    if (cmbSort.SelectedIndex == 2) orderBy = "ORDER BY s.quantity DESC";
                    if (cmbSort.SelectedIndex == 3) orderBy = "ORDER BY s.quantity ASC";
                }
                //string query = $@"SELECT ... {whereClause} {orderBy} LIMIT {pageSize} OFFSET {offset}";
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка загрузки данных склада: " + ex.Message, "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        /// <summary>
        /// Возвращает пользователя в меню при нажатии кнопки "Выход".
        /// </summary>
        private void buttonExit_Click(object sender, EventArgs e)
        {
            NavigateBackToMenu();
        }

        /// <summary>
        /// Экспортирует текущий список склада в CSV-файл и сообщает путь сохранения.
        /// </summary>
        private void btnExportCsv_Click(object sender, EventArgs e)
        {
            if (dataGridView1.Rows.Count == 0)
            {
                MessageBox.Show("Нет данных для экспорта.", "Внимание", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            SaveFileDialog sfd = new SaveFileDialog { Filter = "CSV|*.csv", FileName = $"Stock_{DateTime.Now:yyyyMMdd}.csv" };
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
                    MessageBox.Show($"Файл успешно сохранен:\n{sfd.FileName}", "Экспорт завершен", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Ошибка при экспорте: " + ex.Message, "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }

        /// <summary>
        /// Импортирует данные на склад из CSV-файла (доступно только Администратору).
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
                        if (p.Length >= 2)
                        {
                            string query = $@"INSERT INTO stock (product_id, quantity) VALUES ({p[0]}, {p[1]})";
                            DbHelper.ExecuteNonQuery(query);
                            success++;
                        }
                    }
                    MessageBox.Show($"Успешно импортировано записей: {success}", "Импорт завершен", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    LoadStock();
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Ошибка импорта: " + ex.Message, "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }

        /// <summary>
        /// Формирует отчет в Excel, сохраняет его и сообщает путь без автоматического открытия программы.
        /// </summary>
        private void btnReportExcel_Click(object sender, EventArgs e)
        {
            SaveFileDialog sfd = new SaveFileDialog { Filter = "Excel|*.xlsx", FileName = $"Report_Stock_{DateTime.Now:yyyyMMdd}.xlsx" };
            if (sfd.ShowDialog() != DialogResult.OK) return;

            try
            {
                string whereClause = string.IsNullOrEmpty(searchTerm) ? " " : $"WHERE p.name LIKE '%{searchTerm}%' OR s.location LIKE '%{searchTerm}%'";
                string query = $@"SELECT p.name AS 'Товар', p.sku AS 'Артикул', s.quantity AS 'Кол-во', 
                                         s.reserved_quantity AS 'В резерве', s.min_stock_level AS 'Мин. остаток', s.location AS 'Ячейка'
                                  FROM stock s JOIN products p ON s.product_id = p.id {whereClause} ORDER BY p.name ASC";

                DataTable dt = DbHelper.ExecuteQuery(query);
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

                    worksheet.Cells[1, 1] = "Отчет по складу";
                    worksheet.Cells[1, 1].Font.Bold = true;

                    for (int i = 0; i < dt.Columns.Count; i++)
                        worksheet.Cells[3, i + 1] = dt.Columns[i].ColumnName;

                    int rowIndex = 4;
                    foreach (DataRow row in dt.Rows)
                    {
                        for (int i = 0; i < dt.Columns.Count; i++)
                            worksheet.Cells[rowIndex, i + 1] = row[i].ToString();
                        rowIndex++;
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
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка при формировании отчета Excel: " + ex.Message, "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }
}