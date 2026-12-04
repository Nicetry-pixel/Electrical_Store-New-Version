using System;
using System.IO;
using System.Windows.Forms;

namespace Electrical_Store
{
    public partial class AdminToolsForm : Form
    {
        public AdminToolsForm()
        {
            InitializeComponent();

            this.btnBackup.Click += new EventHandler(this.btnBackup_Click);
            this.btnRestore.Click += new EventHandler(this.btnRestore_Click);
            this.btnExit.Click += new EventHandler(this.btnExit_Click);

            this.FormClosing += AdminToolsForm_FormClosing;
        }

        /// <summary>
        /// Обеспечивает корректный возврат в меню администратора при закрытии формы через крестик.
        /// </summary>
        private void AdminToolsForm_FormClosing(object sender, FormClosingEventArgs e)
        {
            if (e.CloseReason == CloseReason.UserClosing)
            {
                new AdminForm().Show();
            }
        }

        /// <summary>
        /// Создает резервную копию базы данных с помощью утилиты mysqldump и сообщает путь к файлу.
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
                    string mysqldumpPath = @"C:\Program Files\MySQL\MySQL Server 8.0\bin\mysqldump.exe";
                    string dbName = "electrical store";
                    string user = "root";
                    string password = "root";

                    string arguments = $"--host=localhost --user={user} --password={password} --databases \"{dbName}\" --result-file=\"{sfd.FileName}\"";

                    System.Diagnostics.ProcessStartInfo psi = new System.Diagnostics.ProcessStartInfo
                    {
                        FileName = mysqldumpPath,
                        Arguments = arguments,
                        WindowStyle = System.Diagnostics.ProcessWindowStyle.Hidden,
                        CreateNoWindow = true
                    };

                    using (System.Diagnostics.Process process = System.Diagnostics.Process.Start(psi))
                    {
                        process.WaitForExit();
                        if (process.ExitCode == 0)
                        {
                            MessageBox.Show($"Резервная копия успешно создана:\n{sfd.FileName}", "Успех", MessageBoxButtons.OK, MessageBoxIcon.Information);
                        }
                        else
                        {
                            MessageBox.Show("Ошибка при создании дампа. Проверьте путь к mysqldump и пароль.", "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
                        }
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Не удалось запустить mysqldump:\n" + ex.Message + "\nПроверьте путь к утилите.", "Критическая ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }

        /// <summary>
        /// Восстанавливает базу данных из выбранного SQL-файла и выводит сообщение о результате.
        /// </summary>
        private void btnRestore_Click(object sender, EventArgs e)
        {
            OpenFileDialog ofd = new OpenFileDialog
            {
                Filter = "SQL дамп (*.sql)|*.sql",
                Title = "Выберите файл резервной копии для восстановления"
            };

            if (ofd.ShowDialog() != DialogResult.OK) return;

            if (MessageBox.Show("ВНИМАНИЕ! Восстановление БД перезапишет текущие данные!\nВы уверены, что хотите продолжить?", "Подтверждение восстановления", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes)
            {
                return;
            }

            try
            {
                string mysqlPath = @"C:\Program Files\MySQL\MySQL Server 8.0\bin\mysql.exe";
                string dbName = "electrical store";
                string user = "root";
                string password = "root";

                string arguments = $"--host=localhost --user={user} --password={password} \"{dbName}\"";

                System.Diagnostics.ProcessStartInfo psi = new System.Diagnostics.ProcessStartInfo
                {
                    FileName = mysqlPath,
                    Arguments = arguments,
                    WindowStyle = System.Diagnostics.ProcessWindowStyle.Hidden,
                    CreateNoWindow = true,
                    RedirectStandardInput = true,
                    UseShellExecute = false
                };

                using (System.Diagnostics.Process process = System.Diagnostics.Process.Start(psi))
                {
                    using (StreamReader reader = new StreamReader(ofd.FileName))
                    {
                        process.StandardInput.Write(reader.ReadToEnd());
                        process.StandardInput.Close();
                    }

                    process.WaitForExit();

                    if (process.ExitCode == 0)
                    {
                        MessageBox.Show("База данных успешно восстановлена из резервной копии!", "Успех", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    }
                    else
                    {
                        MessageBox.Show("Ошибка при восстановлении. Проверьте корректность файла и пароль.", "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка запуска mysql.exe:\n" + ex.Message + "\nПроверьте путь к утилите.", "Критическая ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        /// <summary>
        /// Выполняет возврат на форму меню администратора.
        /// </summary>
        private void btnExit_Click(object sender, EventArgs e)
        {
            new AdminForm().Show();
            this.Close();
        }
    }
}