using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Electrical_Store
{
    internal static class Program
    {
        [STAThread]
        static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new MyAppContext()); // Запускаем через контекст
        }
    }

    public class MyAppContext : ApplicationContext
    {
        public MyAppContext()
        {
            LoginForm login = new LoginForm();
            login.FormClosed += (s, e) => { if (Application.OpenForms.Count == 0) ExitThread(); };
            login.Show();
        }
    }
}
