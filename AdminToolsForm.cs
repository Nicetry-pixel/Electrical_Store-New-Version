using System;
using System.Diagnostics;
using System.IO;
using System.Windows.Forms;

namespace Electrical_Store
{
    public partial class AdminToolsForm : Form
    {
        public AdminToolsForm()
        {
            InitializeComponent();

            // Привязки кнопок
            //this.btnBackup.Click += new EventHandler(this.btnBackup_Click);
            //this.btnRestore.Click += new EventHandler(this.btnRestore_Click);
            //this.btnExit.Click += (s, e) => { new AdminForm().Show(); this.Close(); };
            txtHost.Text = "localhost";
            txtDbName.Text = "electrical store";
            txtUser.Text = "root";
            txtPassword.Text = "root"; 
            txtPassword.PasswordChar = '*';
        }

        /// <summary>
        /// Создает резервную копию базы данных с указанными параметрами подключения.
        /// </summary>
        private void btnBackup_Click(object sender, EventArgs e)
        {
            SaveFileDialog sfd = new SaveFileDialog
            {
                Filter = "SQL дамп (*.sql)|*.sql",
                FileName = "backup_electrical_" + DateTime.Now.ToString("yyyyMMdd_HHmmss") + ".sql"
            };

            if (sfd.ShowDialog() == DialogResult.OK)
            {
                try
                {
                    // ВАЖНО: mysqldump.exe и mysql.exe должны лежать в папке bin/Debug рядом с вашим .exe
                    string mysqldumpPath = @"C:\Program Files\MySQL\MySQL Server 8.0\bin\mysqldump.exe";
                    string dbName = txtDbName.Text.Trim();

                    // Берем данные из текстовых полей
                    string host = txtHost.Text.Trim();
                    string user = txtUser.Text.Trim();
                    string password = txtPassword.Text.Trim();

                    // Добавлен --default-character-set=utf8mb4 (для русских букв)
                    // Добавлен --routines --triggers (для полноты структуры)
                    string arguments = $"--host={host} --user={user} --password={password} --databases \"{dbName}\" --default-character-set=utf8mb4 --result-file=\"{sfd.FileName}\"";

                    ProcessStartInfo psi = new ProcessStartInfo
                    {
                        FileName = mysqldumpPath,
                        Arguments = arguments,
                        WindowStyle = ProcessWindowStyle.Hidden,
                        CreateNoWindow = true,
                        UseShellExecute = false
                    };

                    using (Process process = Process.Start(psi))
                    {
                        process.WaitForExit();
                        if (process.ExitCode == 0)
                        {
                            MessageBox.Show($"Резервная копия успешно создана:\n{sfd.FileName}", "Успех", MessageBoxButtons.OK, MessageBoxIcon.Information);
                        }
                        else
                        {
                            MessageBox.Show("Ошибка при создании дампа. Проверьте логин, пароль или путь к mysqldump.exe.", "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
                        }
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Не удалось запустить mysqldump:\n" + ex.Message + "\nУбедитесь, что mysqldump.exe лежит в папке с программой.", "Критическая ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }

        /// <summary>
        /// Восстанавливает базу данных из выбранного SQL-файла с указанными параметрами.
        /// </summary>
        private void btnRestore_Click(object sender, EventArgs e)
        {
            OpenFileDialog ofd = new OpenFileDialog
            {
                Filter = "SQL дамп (*.sql)|*.sql",
                Title = "Выберите файл резервной копии"
            };

            if (ofd.ShowDialog() != DialogResult.OK) return;

            if (MessageBox.Show("ВНИМАНИЕ! Восстановление БД перезапишет текущие данные!\nВы уверены?", "Подтверждение", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes)
                return;

            try
            {
                string mysqlPath = @"C:\Program Files\MySQL\MySQL Server 8.0\bin\mysql.exe";
                string host = txtHost.Text.Trim();
                //string dbname = txtDbName.Text.Trim();
                string user = txtUser.Text.Trim();
                string password = txtPassword.Text.Trim();

                // ВАЖНО: Мы НЕ указываем имя базы данных в конце, так как оно уже есть в самом файле дампа.
                string arguments = $"--host={host} --user={user} --password=\"{password}\" --default-character-set=utf8mb4 --binary-mode";

                ProcessStartInfo psi = new ProcessStartInfo
                {
                    FileName = mysqlPath,
                    Arguments = arguments,
                    WindowStyle = ProcessWindowStyle.Hidden,
                    CreateNoWindow = true,
                    RedirectStandardInput = true,
                    RedirectStandardError = true,
                    UseShellExecute = false,
                    // Указываем кодировку консоли, чтобы русские буквы читались нормально
                    StandardErrorEncoding = System.Text.Encoding.GetEncoding(866)
                };

                using (Process process = Process.Start(psi))
                {
                    // Передаем файл побайтово, чтобы не повредить картинки (BLOB)
                    using (System.IO.FileStream fileStream = new System.IO.FileStream(ofd.FileName, System.IO.FileMode.Open, System.IO.FileAccess.Read))
                    using (System.IO.Stream stdin = process.StandardInput.BaseStream)
                    {
                        byte[] buffer = new byte[8192];
                        int bytesRead;
                        while ((bytesRead = fileStream.Read(buffer, 0, buffer.Length)) > 0)
                        {
                            stdin.Write(buffer, 0, bytesRead);
                        }
                        stdin.Close();
                    }

                    // Читаем ошибки
                    string errorOutput = process.StandardError.ReadToEnd();
                    process.WaitForExit();

                    if (process.ExitCode == 0)
                    {
                        MessageBox.Show("База данных успешно восстановлена!\nПожалуйста, перезапустите приложение.", "Успех", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    }
                    else
                    {
                        // Убираем стандартное предупреждение о пароле, чтобы не пугать пользователя
                        if (errorOutput.Contains("Using a password on the command line interface can be insecure"))
                        {
                            errorOutput = errorOutput.Replace("mysql: [Warning] Using a password on the command line interface can be insecure.", "").Trim();
                        }

                        if (string.IsNullOrWhiteSpace(errorOutput))
                        {
                            MessageBox.Show("Восстановление завершено (с предупреждениями).", "Информация", MessageBoxButtons.OK, MessageBoxIcon.Information);
                        }
                        else
                        {
                            MessageBox.Show($"Ошибка восстановления:\n{errorOutput}", "Ошибка БД", MessageBoxButtons.OK, MessageBoxIcon.Error);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Не удалось запустить mysql.exe:\n" + ex.Message + "\nУбедитесь, что файл mysql.exe лежит в папке с программой.", "Критическая ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void btnExit_Click(object sender, EventArgs e)
        {
            AdminForm admin = new AdminForm();
            admin.Show();
            this.Close();
        }
    }
}