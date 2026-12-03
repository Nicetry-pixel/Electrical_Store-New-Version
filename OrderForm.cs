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

            if (Session.CurrentUserRoleId == 4)
            {
                if (button1 != null) button1.Visible = true;
                if (button2 != null) button2.Visible = true;
                if (btnReportExcel != null) btnReportExcel.Visible = true;
                if (btnExportCsv != null) btnExportCsv.Visible = true;
            }
                dataGridView1.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            dataGridView1.MultiSelect = false;
            dataGridView1.ReadOnly = true;
            dataGridView1.AllowUserToAddRows = false;
            dataGridView1.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;

            // Привязываем событие маскировки ОДИН РАЗ при создании формы
            dataGridView1.CellFormatting += new DataGridViewCellFormattingEventHandler(DataGridView1_CellFormatting);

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
                cmbSort.SelectedIndexChanged += (s, e) => { currentPage = 1; LoadOrders(); };
            }

            cmbSort.Items.Clear();
            cmbSort.Items.AddRange(new object[] { "Все заказы", "new", "processing", "shipped", "delivered", "cancelled" });
            cmbSort.SelectedIndex = 0;

            cmbSort.SelectedIndexChanged += (s, e) => { currentPage = 1; LoadOrders(); };
            btnResetFilter.Click += (s, e) =>
            {
                cmbSort.SelectedIndex = 0; txtSearch.Clear(); currentPage = 1;

                LoadOrders();
            };
        }

        private void btnSearch_Click(object sender, EventArgs e)
        {
            searchTerm = txtSearch.Text.Trim();
            currentPage = 1;
            LoadOrders();
        }

        private void btnImportCsv_Click(object sender, EventArgs e)
        {
            try
            {
                string whereClause = "";

                if (!string.IsNullOrEmpty(searchTerm))
                {
                    whereClause += $"AND (o.order_number LIKE '%{searchTerm}%' OR o.customer_name LIKE '%{searchTerm}%') ";
                }

                // Фильтр по статусу
                if (cmbSort.SelectedIndex > 0) // Если выбран не "Все заказы"
                {
                    whereClause += $"AND (o.status = '{cmbSort.Text}') ";
                }

                if (!string.IsNullOrEmpty(whereClause))
                {
                    whereClause = "WHERE " + whereClause.Substring(4);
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
                          LIMIT {pageSize} OFFSET {offset}";

                dataGridView1.DataSource = DbHelper.ExecuteQuery(query);

                // 5. Настройка заголовков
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

                UpdatePageButtons();
            }
            catch (Exception ex) { MessageBox.Show("Ошибка: " + ex.Message); }
        }

        // Безопасная маскировка
        private void DataGridView1_CellFormatting(object sender, DataGridViewCellFormattingEventArgs e)
        {
            if (e.ColumnIndex < 0 || e.Value == null || dataGridView1.Columns.Count == 0) return;
            if (dataGridView1.Columns["customer_name"] != null && e.ColumnIndex == dataGridView1.Columns["customer_name"].Index)
                e.Value = Utils.MaskName(e.Value.ToString());
            if (dataGridView1.Columns["customer_phone"] != null && e.ColumnIndex == dataGridView1.Columns["customer_phone"].Index)
                e.Value = Utils.MaskPhone(e.Value.ToString());
        }

        private void UpdatePageButtons()
        {
            int totalPages = (int)Math.Ceiling((double)totalRecords / pageSize);
            if (totalPages == 0) totalPages = 1;

            if (label1 != null) label1.Text = $"Всего записей: {totalRecords} | Стр. {currentPage} из {totalPages}";

            try
            {
                button2.Enabled = currentPage < totalPages; // Вперёд
                button3.Enabled = currentPage > 1;          // Назад
            }
            catch { }
        }

        private void button4_Click(object sender, EventArgs e) { int t = (int)Math.Ceiling((double)totalRecords / pageSize); if (currentPage < t) { currentPage++; LoadOrders(); } }
        private void button6_Click(object sender, EventArgs e) { if (currentPage > 1) { currentPage--; LoadOrders(); } }

        private void buttonAdd_Click(object sender, EventArgs e)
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
            else MessageBox.Show("Выберите заказ.");
        }

        private void btnExit_Click(object sender, EventArgs e)
        {
            if (Session.CurrentUserRoleId == 1 || Session.CurrentUserRoleId == 5) { new AdminForm().Show(); }
            else if (Session.CurrentUserRoleId == 2) { new MechendaizerForm().Show(); }
            else { new BuyerForm().Show(); }
            this.Close();
        }

        // 1. Метод, которого не хватает для события Load (Загрузка формы)
        private void OrderForm_Load(object sender, EventArgs e)
        {
            // Если вы уже вызываете LoadOrders() в конструкторе, здесь можно оставить пусто.
            // Или продублировать вызов, если данные не грузятся.
        }

        // 2. Метод для Двойного клика по таблице (Удаление)
        private void dataGridView1_CellContentDoubleClick(object sender, DataGridViewCellEventArgs e)
        {
            // Проверяем, что кликнули по строке с данными, а не по заголовку
            if (e.RowIndex >= 0)
            {
                // Получаем ID и номер заказа
                if (dataGridView1.Rows[e.RowIndex].Cells["id"].Value == null) return;

                int id = Convert.ToInt32(dataGridView1.Rows[e.RowIndex].Cells["id"].Value);
                string orderNumber = dataGridView1.Rows[e.RowIndex].Cells["order_number"].Value.ToString();

                // Запрещаем удалять завершенные заказы (пункт 7 из вашего ТЗ)
                string status = dataGridView1.Rows[e.RowIndex].Cells["status"].Value.ToString();
                if (status == "delivered" || status == "cancelled")
                {
                    MessageBox.Show("Этот заказ завершен или отменен. Удаление запрещено!", "Внимание", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                // Подтверждение
                if (MessageBox.Show($"Вы точно хотите удалить заказ №{orderNumber}?", "Подтверждение удаления", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) == DialogResult.Yes)
                {
                    try
                    {
                        DbHelper.ExecuteNonQuery($"DELETE FROM orders WHERE id = {id}");
                        MessageBox.Show("Заказ удален!");
                        LoadOrders(); // Обновляем таблицу
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show("Ошибка при удалении: " + ex.Message, "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }
                }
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
        private void btnReportExcel_Click(object sender, EventArgs e)
        {
            SaveFileDialog sfd = new SaveFileDialog();
            sfd.Filter = "Excel файлы (*.xlsx)|*.xlsx";
            sfd.FileName = $"Отчет_Заказы_{DateTime.Now:yyyyMMdd}.xlsx";
            if (sfd.ShowDialog() != DialogResult.OK) return;

            // Получаем данные из БД
            string query = @"SELECT o.order_number, o.customer_name, o.status, o.total_amount, o.created_at 
                     FROM orders o ORDER BY o.created_at DESC";
            DataTable dt = DbHelper.ExecuteQuery(query);

            if (dt.Rows.Count == 0)
            {
                MessageBox.Show("Нет данных для отчета.");
                return;
            }

            // --- РАБОТА С EXCEL ---
            dynamic excelApp = null;
            dynamic workbook = null;
            dynamic worksheet = null;
            // -------------------------

            try
            {
                // Создаем приложение через ProgID (позднее связывание)
                Type excelType = Type.GetTypeFromProgID("Excel.Application");
                excelApp = Activator.CreateInstance(excelType);

                excelApp.Visible = true; // Теперь это свойство будет найдено
                workbook = excelApp.Workbooks.Add();
                worksheet = workbook.Sheets[1];

                // 1. Заголовок
                worksheet.Cells[1, 1] = "Отчет по заказам магазина «Электрика»";
                // Для работы с Range через dynamic нужно использовать .GetType().InvokeMember 
                // или просто обращаться к ячейкам напрямую, чтобы не усложнять код.
                worksheet.Cells[1, 1].Font.Bold = true;
                worksheet.Cells[1, 1].Font.Size = 14;

                // 2. Шапка таблицы
                worksheet.Cells[3, 1] = "Номер заказа";
                worksheet.Cells[3, 2] = "Клиент";
                worksheet.Cells[3, 3] = "Статус";
                worksheet.Cells[3, 4] = "Сумма";
                worksheet.Cells[3, 5] = "Дата";

                // ... (заполнение данными через цикл как у вас было, 
                // но уберите типы Excel.Range, используйте просто dynamic или переменные)

                // 3. Заполнение данными (пример)
                int rowIndex = 4;
                foreach (DataRow row in dt.Rows)
                {
                    worksheet.Cells[rowIndex, 1] = row["order_number"].ToString();
                    worksheet.Cells[rowIndex, 2] = row["customer_name"].ToString();
                    worksheet.Cells[rowIndex, 3] = row["status"].ToString();
                    worksheet.Cells[rowIndex, 4] = Convert.ToDecimal(row["total_amount"]);
                    worksheet.Cells[rowIndex, 5] = Convert.ToDateTime(row["created_at"]).ToString("dd.MM.yyyy");
                    rowIndex++;
                }

                // Автоширина
                worksheet.Columns.AutoFit();

                // Сохраняем
                workbook.SaveAs(sfd.FileName);
                MessageBox.Show("Отчет успешно создан!", "Успех", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка Excel: " + ex.Message, "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                // Освобождение ресурсов (опционально, но полезно)
                if (workbook != null) System.Runtime.InteropServices.Marshal.ReleaseComObject(workbook);
                if (excelApp != null) System.Runtime.InteropServices.Marshal.ReleaseComObject(excelApp);
            }
        } 
    }
}