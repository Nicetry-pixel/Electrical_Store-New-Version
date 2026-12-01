using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Text;
using System.Windows.Forms;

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
    }
}