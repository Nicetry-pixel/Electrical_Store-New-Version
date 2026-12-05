using System;
using System.Data;
using System.Drawing;
using System.Windows.Forms;

namespace Electrical_Store
{
    public partial class DictForm : Form
    {
        private string currentTable = "categories";

        public DictForm()
        {
            InitializeComponent();

            this.FormClosing += (s, e) =>
            {
                if (e.CloseReason == CloseReason.UserClosing) new AdminForm().Show();
            };

            dataGridView1.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            dataGridView1.MultiSelect = false;
            dataGridView1.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            dataGridView1.DefaultCellStyle.Font = new Font("Verdana", 10F);

            dataGridView1.CellDoubleClick += (s, e) =>
            {
                if (e.RowIndex >= 0)
                {
                    int id = Convert.ToInt32(dataGridView1.Rows[e.RowIndex].Cells["id"].Value);
                    if (new DictItemForm(currentTable, id).ShowDialog() == DialogResult.OK) LoadDictionary();
                }
            };

            LoadDictionary();
        }

        private void LoadDictionary()
        {
            try
            {
                dataGridView1.DataSource = DbHelper.ExecuteQuery($"SELECT * FROM {currentTable}");
                if (dataGridView1.Columns["id"] != null) dataGridView1.Columns["id"].Visible = false;
            }
            catch (Exception ex) { MessageBox.Show("Ошибка загрузки: " + ex.Message); }
        }

        private void категорииToolStripMenuItem_Click(object sender, EventArgs e) { currentTable = "categories"; LoadDictionary(); }
        private void ролиToolStripMenuItem_Click(object sender, EventArgs e) { currentTable = "roles"; LoadDictionary(); }
        private void поставщикиToolStripMenuItem_Click(object sender, EventArgs e) { currentTable = "suppliers"; LoadDictionary(); }

        private void btnAdd_Click(object sender, EventArgs e)
        {
            if (new DictItemForm(currentTable).ShowDialog() == DialogResult.OK) LoadDictionary();
        }

        private void btnDelete_Click(object sender, EventArgs e)
        {
            if (dataGridView1.SelectedRows.Count > 0)
            {
                int id = Convert.ToInt32(dataGridView1.SelectedRows[0].Cells["id"].Value);
                if (MessageBox.Show("Удалить запись?", "Внимание", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) == DialogResult.Yes)
                {
                    try { DbHelper.ExecuteNonQuery($"DELETE FROM {currentTable} WHERE id = {id}"); LoadDictionary(); }
                    catch (Exception ex) { MessageBox.Show("Невозможно удалить. Запись используется в других таблицах.\n" + ex.Message, "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Stop); }
                }
            }
        }

        private void btnExit_Click(object sender, EventArgs e)
        {
            new AdminForm().Show();
            this.Close();
        }
    }
}