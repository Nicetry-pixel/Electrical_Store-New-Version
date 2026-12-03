using System;
using System.Data;
using System.Drawing;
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

            if (btnSearch != null) btnSearch.Click += (s, e) => { searchTerm = txtSearch.Text.Trim(); currentPage = 1; LoadStock(); };
            if (buttonPrev != null) buttonPrev.Click += (s, e) => { if (currentPage > 1) { currentPage--; LoadStock(); } };
            if (buttonNext != null) buttonNext.Click += (s, e) => { if (currentPage < (int)Math.Ceiling((double)totalRecords / pageSize)) { currentPage++; LoadStock(); } };

            LoadStock();
        }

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
            }
            catch (Exception ex) { MessageBox.Show("Ошибка: " + ex.Message); }
        }

        private void btnReportExcel_Click(object sender, EventArgs e)
        {
            SaveFileDialog sfd = new SaveFileDialog();
            sfd.Filter = "Excel файлы (*.xlsx)|*.xlsx";
            sfd.FileName = $"Отчет_Склад_{DateTime.Now:yyyyMMdd}.xlsx";
            if (sfd.ShowDialog() != DialogResult.OK) return;

            try
            {
                string whereClause = string.IsNullOrEmpty(searchTerm) ? " " : $"WHERE p.name LIKE '%{searchTerm}%' OR s.location LIKE '%{searchTerm}%'";
                string query = $@"SELECT p.name AS 'Товар', p.sku AS 'Артикул', s.quantity AS 'Кол-во', s.reserved_quantity AS 'В резерве', s.min_stock_level AS 'Мин. остаток', s.location AS 'Ячейка'
                                  FROM stock s JOIN products p ON s.product_id = p.id {whereClause} ORDER BY p.name ASC";
                DataTable dt = DbHelper.ExecuteQuery(query);

                if (dt.Rows.Count == 0) return;

                dynamic excelApp = null; dynamic workbook = null; dynamic worksheet = null;
                try
                {
                    excelApp = Activator.CreateInstance(Type.GetTypeFromProgID("Excel.Application"));
                    excelApp.Visible = false; // ОБЯЗАТЕЛЬНО СКРЫВАЕМ, чтобы пользователь не закрыл Excel крестиком!
                    workbook = excelApp.Workbooks.Add();
                    worksheet = workbook.Sheets[1];

                    worksheet.Cells[1, 1] = "Отчет по складу";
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

        private void buttonExit_Click(object sender, EventArgs e)
        {
            if (Session.CurrentUserRoleId == 1) new AdminForm().Show();
            else if (Session.CurrentUserRoleId == 2) new MechendaizerForm().Show();
            else new BuyerForm().Show();
            this.Close();
        }

        private void dataGridView1_CellContentDoubleClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex >= 0 && dataGridView1.Rows[e.RowIndex].Cells["id"].Value != null)
            {
                if (MessageBox.Show("Удалить запись со склада?", "Подтверждение", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) == DialogResult.Yes)
                {
                    try
                    {
                        DbHelper.ExecuteNonQuery($"DELETE FROM stock WHERE id = {dataGridView1.Rows[e.RowIndex].Cells["id"].Value}");
                        LoadStock();
                    }
                    catch (Exception ex) { MessageBox.Show("Ошибка: " + ex.Message); }
                }
            }
        }
    }
}