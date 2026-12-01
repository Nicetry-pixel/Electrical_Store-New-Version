using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Text;
using System.Windows.Forms;
using Word = Microsoft.Office.Interop.Word;
namespace Electrical_Store
{
    public partial class CheakForm : Form
    {
        // Сохраняем данные в переменные класса, чтобы кнопка печати имела к ним доступ
        private string _clientName;
        private string _checkNumber;
        private List<BukketForm.CartItem> _items;
        private decimal _total;

        public CheakForm(string clientName, string checkNumber, List<BukketForm.CartItem> items, decimal total)
        {
            InitializeComponent();

            _clientName = clientName;
            _checkNumber = checkNumber;
            _items = items;
            _total = total;

            // Выводим на форму
            label1.Text = $"ФИО Клиента: {_clientName}";
            label3.Text = $"Номер чека: {_checkNumber}";
            label8.Text = $"Общая сумма: {_total:F2} рублей";

            dataGridView1.DataSource = items;
            FormatGrid();
        }

        private void FormatGrid()
        {
            dataGridView1.ReadOnly = true;
            dataGridView1.AllowUserToAddRows = false;
            dataGridView1.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            dataGridView1.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            dataGridView1.DefaultCellStyle.Font = new Font("Verdana", 10F, FontStyle.Regular);
            dataGridView1.RowTemplate.Height = 30;

            if (dataGridView1.Columns["ProductId"] != null) dataGridView1.Columns["ProductId"].Visible = false;
            if (dataGridView1.Columns["ProductName"] != null) { dataGridView1.Columns["ProductName"].HeaderText = "Наименование"; dataGridView1.Columns["ProductName"].FillWeight = 50; }
            if (dataGridView1.Columns["Quantity"] != null) { dataGridView1.Columns["Quantity"].HeaderText = "Кол-во"; dataGridView1.Columns["Quantity"].FillWeight = 15; }
            if (dataGridView1.Columns["Price"] != null) { dataGridView1.Columns["Price"].HeaderText = "Цена"; dataGridView1.Columns["Price"].DefaultCellStyle.Format = "F2"; dataGridView1.Columns["Price"].FillWeight = 15; }
            if (dataGridView1.Columns["Total"] != null) { dataGridView1.Columns["Total"].HeaderText = "Сумма"; dataGridView1.Columns["Total"].DefaultCellStyle.Format = "F2"; dataGridView1.Columns["Total"].FillWeight = 20; }
        }

        // --- ВЫГРУЗКА В WORD (через HTML) ---
        private void buttonPrint_Click(object sender, EventArgs e)
        {
            try
            {
                // 1. Формируем HTML-код чека
                StringBuilder sb = new StringBuilder();
                sb.AppendLine("<html><head><meta charset='utf-8'><style>");
                sb.AppendLine("body { font-family: 'Times New Roman', Times, serif; }");
                sb.AppendLine("table { width: 100%; border-collapse: collapse; margin-top: 20px; }");
                sb.AppendLine("th, td { border: 1px solid black; padding: 8px; text-align: left; }");
                sb.AppendLine("th { background-color: #f2f2f2; }");
                sb.AppendLine("h2 { text-align: center; }");
                sb.AppendLine("</style></head><body>");

                sb.AppendLine($"<h2>Товарный чек № {_checkNumber}</h2>");
                sb.AppendLine($"<p><b>Клиент:</b> {_clientName}</p>");
                sb.AppendLine($"<p><b>Дата:</b> {DateTime.Now.ToShortDateString()} {DateTime.Now.ToShortTimeString()}</p>");

                sb.AppendLine("<table>");
                sb.AppendLine("<tr><th>№</th><th>Наименование товара</th><th>Кол-во</th><th>Цена (руб.)</th><th>Сумма (руб.)</th></tr>");

                int index = 1;
                foreach (var item in _items)
                {
                    sb.AppendLine($"<tr>");
                    sb.AppendLine($"<td>{index++}</td>");
                    sb.AppendLine($"<td>{item.ProductName}</td>");
                    sb.AppendLine($"<td>{item.Quantity}</td>");
                    sb.AppendLine($"<td>{item.Price:F2}</td>");
                    sb.AppendLine($"<td>{item.Total:F2}</td>");
                    sb.AppendLine($"</tr>");
                }

                sb.AppendLine("</table>");
                sb.AppendLine($"<h3>ИТОГО К ОПЛАТЕ: {_total:F2} руб.</h3>");
                sb.AppendLine("<br><br><p>Спасибо за покупку!</p>");
                sb.AppendLine("</body></html>");

                // 2. Сохраняем файл
                string filePath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, $"Чек_{_checkNumber}.doc");
                File.WriteAllText(filePath, sb.ToString(), Encoding.UTF8);

                // 3. Открываем файл (по умолчанию откроется в браузере или Word)
                System.Diagnostics.Process.Start(filePath);

                MessageBox.Show("Чек успешно сформирован и открыт для печати!", "Успех", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка при формировании чека: " + ex.Message, "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void buttonExit_Click(object sender, EventArgs e)
        {
            this.Close();
        }

        private void button2_Click(object sender, EventArgs e)
        {
            SaveFileDialog sfd = new SaveFileDialog();
            sfd.Filter = "Word файлы (*.docx)|*.docx";
            sfd.FileName = $"Чек_{_checkNumber}.docx";

            if (sfd.ShowDialog() != DialogResult.OK) return;

            dynamic wordApp = null;
            dynamic doc = null;

            try
            {
                Type wordType = Type.GetTypeFromProgID("Word.Application");
                wordApp = Activator.CreateInstance(wordType);
                wordApp.Visible = true;

                doc = wordApp.Documents.Add();

                // Заголовок (работает через dynamic)
                doc.Content.Text = $"ТОВАРНЫЙ ЧЕК № {_checkNumber}\n";
                doc.Content.Font.Size = 16;
                doc.Content.Font.Bold = 1;

                // Данные клиента
                doc.Content.InsertAfter($"\nКлиент: {_clientName}\nДата: {DateTime.Now:dd.MM.yyyy HH:mm}\n");

                // Таблица (через dynamic)
                dynamic table = doc.Tables.Add(doc.Range(), _items.Count + 1, 4);
                table.Borders.Enable = 1;

                // Заполнение шапки
                table.Cell(1, 1).Range.Text = "Товар";
                table.Cell(1, 2).Range.Text = "Кол-во";
                table.Cell(1, 3).Range.Text = "Цена";
                table.Cell(1, 4).Range.Text = "Сумма";

                // Заполнение строк
                int rowIndex = 2;
                foreach (var item in _items)
                {
                    table.Cell(rowIndex, 1).Range.Text = item.ProductName;
                    table.Cell(rowIndex, 2).Range.Text = item.Quantity.ToString();
                    table.Cell(rowIndex, 3).Range.Text = $"{item.Price:F2} руб.";
                    table.Cell(rowIndex, 4).Range.Text = $"{item.Total:F2} руб.";
                    rowIndex++;
                }

                // Итог
                doc.Content.InsertAfter($"\nИТОГО К ОПЛАТЕ: {_total:F2} руб.");

                // Сохраняем
                doc.SaveAs2(sfd.FileName);
                MessageBox.Show("Чек сформирован в Word!", "Успех", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка Word: " + ex.Message, "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                if (doc != null) System.Runtime.InteropServices.Marshal.ReleaseComObject(doc);
                if (wordApp != null) System.Runtime.InteropServices.Marshal.ReleaseComObject(wordApp);
            }
        }
    }
}