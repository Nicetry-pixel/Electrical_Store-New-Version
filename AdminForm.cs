using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Electrical_Store
{
    public partial class AdminForm : Form
    {
        public AdminForm()
        {
            InitializeComponent();

            AutoBackupDatabase();

            this.btnRestore.Click += new EventHandler(this.btnRestore_Click);
        }

        private void AutoBackupDatabase()
        {
            try
            {
                // 1. Создаем папку для бэкапов (в папке с программой, рядом с .exe)
                string backupFolder = System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Backups");
                if (!System.IO.Directory.Exists(backupFolder))
                {
                    System.IO.Directory.CreateDirectory(backupFolder);
                }

                // 2. Формируем имя файла (например, backup_2023-10-25.sql)
                string dateStr = DateTime.Now.ToString("yyyy-MM-dd");
                string backupFile = System.IO.Path.Combine(backupFolder, $"backup_{dateStr}.sql");

                // 3. Проверяем, есть ли уже копия за сегодня. Если есть — ничего не делаем.
                if (System.IO.File.Exists(backupFile))
                {
                    return;
                }

                // 4. ВНИМАНИЕ: Замените этот путь на ваш реальный путь к mysqldump.exe
                // Обычно он лежит в: C:\Program Files\MySQL\MySQL Server 8.0\bin\mysqldump.exe
                string mysqldumpPath = @"C:\Program Files\MySQL\MySQL Server 8.0\bin\mysqldump.exe";

                // Данные для подключения (как в DbHelper.cs)
                string dbName = "electrical store";
                string user = "root";
                string password = "root123"; // Ваш пароль

                // Формируем команду
                string arguments = $"--host=localhost --user={user} --password={password} --databases \"{dbName}\" --result-file=\"{backupFile}\"";

                System.Diagnostics.ProcessStartInfo psi = new System.Diagnostics.ProcessStartInfo();
                psi.FileName = mysqldumpPath;
                psi.Arguments = arguments;
                psi.WindowStyle = System.Diagnostics.ProcessWindowStyle.Hidden; // Скрываем черное окно
                psi.CreateNoWindow = true;

                // 5. Запускаем процесс
                using (System.Diagnostics.Process process = System.Diagnostics.Process.Start(psi))
                {
                    process.WaitForExit(); // Ждем завершения копирования

                    // Можно вывести сообщение только если бэкап прошел успешно
                    if (process.ExitCode == 0)
                    {
                        MessageBox.Show("Автоматическая резервная копия успешно создана!", "Бэкап", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    }
                }
            }
            catch (Exception ex)
            {
                // Если произошла ошибка (например, не найден mysqldump), 
                // лучше не пугать пользователя при входе, а просто записать ошибку в лог-файл или вывести в консоль.
                MessageBox.Show("Ошибка авто-бэкапа: " + ex.Message);
            }
        }

        private void button5_Click(object sender, EventArgs e)
        {
            SessionManager.StopTracking();
            LoginForm form = new LoginForm();
            form.Show();
            this.Close();
        }

        private void button2_Click(object sender, EventArgs e)
        {
            UserForm usr = new UserForm();
            usr.Show();
            this.Hide(); // Скрываем меню, а не закрываем
        }

        private void button3_Click(object sender, EventArgs e)
        {
            ProductForm product = new ProductForm(false);
            product.Show();
            this.Hide();
        }

        private void button4_Click(object sender, EventArgs e)
        {
            OrderMechendaizerForm order = new OrderMechendaizerForm();
            order.Show();
            this.Close();
        }

        private void button1_Click(object sender, EventArgs e)
        {
            StockForm stock = new StockForm();
            stock.Show();
            this.Close();       
        }

        private void btnBackup_Click(object sender, EventArgs e)
        {
            SaveFileDialog sfd = new SaveFileDialog();
            sfd.Filter = "SQL дамп (*.sql)|*.sql";
            sfd.FileName = "backup_electrical_" + DateTime.Now.ToString("yyyyMMdd_HHmmss") + ".sql";

            if (sfd.ShowDialog() == DialogResult.OK)
            {
                try
                {
                    // ВНИМАНИЕ: Замените путь к mysqldump.exe на ваш реальный путь!
                    // Обычно он лежит в: C:\Program Files\MySQL\MySQL Server 8.0\bin\mysqldump.exe
                    string mysqldumpPath = @"C:\Program Files\MySQL\MySQL Server 8.0\bin\mysqldump.exe";

                    // Ваши данные для подключения (должны совпадать с DbHelper.cs)
                    string dbName = "electrical store";
                    string user = "root";
                    string password = "root"; // Ваш пароль
                    string host = "localhost";

                    // Формируем команду
                    string arguments = $"--host={host} --user={user} --password={password} --databases \"{dbName}\" --result-file=\"{sfd.FileName}\"";

                    System.Diagnostics.ProcessStartInfo psi = new System.Diagnostics.ProcessStartInfo();
                    psi.FileName = mysqldumpPath;
                    psi.Arguments = arguments;
                    psi.WindowStyle = System.Diagnostics.ProcessWindowStyle.Hidden; // Скрываем черное окно консоли

                    using (System.Diagnostics.Process process = System.Diagnostics.Process.Start(psi))
                    {
                        process.WaitForExit(); // Ждем завершения копирования

                        if (process.ExitCode == 0)
                            MessageBox.Show("Резервная копия успешно создана!", "Успех", MessageBoxButtons.OK, MessageBoxIcon.Information);
                        else
                            MessageBox.Show("Ошибка при создании дампа. Проверьте путь к mysqldump и пароль.", "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Не удалось запустить mysqldump: " + ex.Message + "\nПроверьте путь к утилите.", "Критическая ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }
        private void btnRestore_Click(object sender, EventArgs e)
        {
            // 1. Выбираем файл бэкапа
            OpenFileDialog ofd = new OpenFileDialog();
            ofd.Filter = "SQL дамп (*.sql)|*.sql";
            ofd.Title = "Выберите файл резервной копии для восстановления";

            if (ofd.ShowDialog() != DialogResult.OK) return;

            // 2. Обязательное подтверждение (ведь это перезапишет текущую БД)
            if (MessageBox.Show("ВНИМАНИЕ! Восстановление БД перезапишет текущие данные!\nВы уверены, что хотите продолжить?",
                                "Подтверждение восстановления", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes)
            {
                return;
            }

            try
            {
                // 3. Путь к mysql.exe (утилита командной строки MySQL)
                // Обычно лежит там же, где и mysqldump.exe
                string mysqlPath = @"C:\Program Files\MySQL\MySQL Server 8.0\bin\mysql.exe";

                // Данные подключения (как в DbHelper.cs)
                string dbName = "electrical store";
                string user = "root";
                string password = "root";

                // Формируем команду: mysql -u root -p[pass] [dbname] < [file.sql]
                // В C# перенаправление ввода (<) делается через StandardInput
                string arguments = $"--host=localhost --user={user} --password={password} \"{dbName}\"";

                System.Diagnostics.ProcessStartInfo psi = new System.Diagnostics.ProcessStartInfo();
                psi.FileName = mysqlPath;
                psi.Arguments = arguments;
                psi.WindowStyle = System.Diagnostics.ProcessWindowStyle.Hidden;
                psi.CreateNoWindow = true;
                psi.RedirectStandardInput = true; // Важно! Позволяет передать файл в консоль
                psi.UseShellExecute = false;

                // 4. Запускаем процесс и "скармливаем" ему наш SQL-файл
                using (System.Diagnostics.Process process = System.Diagnostics.Process.Start(psi))
                {
                    using (System.IO.StreamReader reader = new System.IO.StreamReader(ofd.FileName))
                    {
                        process.StandardInput.Write(reader.ReadToEnd());
                        process.StandardInput.Close();
                    }

                    process.WaitForExit();

                    if (process.ExitCode == 0)
                    {
                        MessageBox.Show("База данных успешно восстановлена из резервной копии!", "Успех", MessageBoxButtons.OK, MessageBoxIcon.Information);
                        // Опционально: можно перезапустить программу, чтобы обновить все данные
                        // Application.Restart(); 
                    }
                    else
                    {
                        MessageBox.Show("Ошибка при восстановлении. Проверьте корректность файла и пароль.", "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка запуска mysql.exe: " + ex.Message + "\nПроверьте путь к утилите.", "Критическая ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }
}
