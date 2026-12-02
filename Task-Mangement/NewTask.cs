using Microsoft.Data.SqlClient;
using System;
using System.ComponentModel;
using System.Drawing;
using System.Windows.Forms;

namespace Task_Mangement
{
    public partial class NewTask : Form
    {
        private string selectedPriority = "Medium";
        private const string TitlePlaceholder = "Review lecture notes";
        private const string DescPlaceholder = "Chapters 4 and 5 before the quiz";

        public NewTask()
        {
            InitializeComponent();
            SetupFormDefaults();
        }

        private void SetupFormDefaults()
        {
            this.StartPosition = FormStartPosition.CenterParent;
            this.FormBorderStyle = FormBorderStyle.FixedDialog;
            this.MaximizeBox = false;

            // تظبيط اختيارات Status لتطابق الداشبورد
            cmbStatus.DropDownStyle = ComboBoxStyle.DropDownList;
            cmbStatus.Items.Clear();
            cmbStatus.Items.AddRange(new object[] { "To Do", "In Progress", "Done" });
            cmbStatus.SelectedIndex = 0;

            // الافتراضي في Priority هو Medium
            selectedPriority = "Medium";
            btnLow.BackColor = Color.WhiteSmoke;
            btnMedium.BackColor = Color.Moccasin;
            btnHigh.BackColor = Color.WhiteSmoke;
            btnUrgent.BackColor = Color.WhiteSmoke;

            // تفعيل الـ Placeholder لخانتي العنوان والوصف
            txtTitle.ForeColor = Color.Gray;
            txtTitle.Enter += (s, e) =>
            {
                if (txtTitle.Text == TitlePlaceholder)
                {
                    txtTitle.Text = "";
                    txtTitle.ForeColor = Color.Black;
                }
            };
            txtTitle.Leave += (s, e) =>
            {
                if (string.IsNullOrWhiteSpace(txtTitle.Text))
                {
                    txtTitle.Text = TitlePlaceholder;
                    txtTitle.ForeColor = Color.Gray;
                }
            };

            txtdescripition.ForeColor = Color.Gray;
            txtdescripition.Enter += (s, e) =>
            {
                if (txtdescripition.Text == DescPlaceholder)
                {
                    txtdescripition.Text = "";
                    txtdescripition.ForeColor = Color.Black;
                }
            };
            txtdescripition.Leave += (s, e) =>
            {
                if (string.IsNullOrWhiteSpace(txtdescripition.Text))
                {
                    txtdescripition.Text = DescPlaceholder;
                    txtdescripition.ForeColor = Color.Gray;
                }
            };
        }

        private void PriorityButton_Click(object sender, EventArgs e)
        {
            btnLow.BackColor = Color.WhiteSmoke;
            btnMedium.BackColor = Color.WhiteSmoke;
            btnHigh.BackColor = Color.WhiteSmoke;
            btnUrgent.BackColor = Color.WhiteSmoke;

            Button clickedBtn = (Button)sender;
            clickedBtn.BackColor = Color.Moccasin;
            selectedPriority = clickedBtn.Text;
        }

        private void btnSave_Click(object sender, EventArgs e)
        {
            string title = txtTitle.Text.Trim();
            if (string.IsNullOrEmpty(title) || title == TitlePlaceholder)
            {
                MessageBox.Show("Please enter a task title.", "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                txtTitle.Focus();
                return;
            }

            string description = txtdescripition.Text.Trim();
            if (description == DescPlaceholder)
            {
                description = "";
            }

            string status = cmbStatus.SelectedItem != null ? cmbStatus.SelectedItem.ToString() : "To Do";
            DateTime deadline = dtpDeadline.Value.Date;
            bool remind = chkRemind.Checked;

            try
            {
                using (SqlConnection conn = DbHelper.GetConnection())
                {
                    string query = @"INSERT INTO Tasks (Title, Description, Priority, Status, Deadline, RemindOneDayBefore, ProjectID, AssignedTo)
                                     VALUES (@Title, @Description, @Priority, @Status, @Deadline, @Remind, NULL, @UserID)";

                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@Title", title);
                        cmd.Parameters.AddWithValue("@Description", string.IsNullOrEmpty(description) ? (object)DBNull.Value : description);
                        cmd.Parameters.AddWithValue("@Priority", selectedPriority);
                        cmd.Parameters.AddWithValue("@Status", status);
                        cmd.Parameters.AddWithValue("@Deadline", deadline);
                        cmd.Parameters.AddWithValue("@Remind", remind);
                        cmd.Parameters.AddWithValue("@UserID", DbHelper.CurrentUserID);

                        conn.Open();
                        cmd.ExecuteNonQuery();
                    }
                }

                MessageBox.Show("The task has been saved successfully!", "Success", MessageBoxButtons.OK, MessageBoxIcon.Information);
                this.DialogResult = DialogResult.OK;
                this.Close();
            }
            catch (SqlException ex)
            {
                MessageBox.Show("Database error while saving task: " + ex.Message, "Database Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void btnCancel_Click(object sender, EventArgs e)
        {
            this.DialogResult = DialogResult.Cancel;
            this.Close();
        }

        private void label1_Click(object sender, EventArgs e) { }
        private void lblPersonalBadge_Click(object sender, EventArgs e) { }
        private void label1_Click_1(object sender, EventArgs e) { }
        private void lbldescripition_Click(object sender, EventArgs e) { }
        private void NewTask_Load(object sender, EventArgs e) { }
        private void label1_Click_2(object sender, EventArgs e) { }
        private void lbldeadline_Click(object sender, EventArgs e) { }
        private void txtTitle_TextChanged(object sender, EventArgs e) { }
        private void backgroundWorker2_DoWork(object sender, DoWorkEventArgs e) { }
        private void backgroundWorker1_DoWork(object sender, DoWorkEventArgs e) { }
        private void lbltittle_Click(object sender, EventArgs e) { }
        private void btnlow_Click(object sender, EventArgs e) { }
        private void btnHigh_Click(object sender, EventArgs e) { }
        private void btnUrgent_Click(object sender, EventArgs e) { }
    }
}