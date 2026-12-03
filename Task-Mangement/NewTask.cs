using Microsoft.Data.SqlClient;
using System;
using System.ComponentModel;
using System.Drawing;
using System.Windows.Forms;

namespace Task_Mangement
{
    public partial class NewTask : Form
    {
        private readonly int? editTaskId = null;
        private string selectedPriority = "Medium";
        private const string TitlePlaceholder = "Review lecture notes";
        private const string DescPlaceholder = "Chapters 4 and 5 before the quiz";

        public NewTask()
        {
            InitializeComponent();
            SetupFormDefaults();
        }

        public NewTask(int taskId)
        {
            this.editTaskId = taskId;
            InitializeComponent();
            SetupFormDefaults();
            LoadTaskForEdit(taskId);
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
            SetPrioritySelection("Medium");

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

        private void SetPrioritySelection(string priority)
        {
            btnLow.BackColor = Color.WhiteSmoke;
            btnMedium.BackColor = Color.WhiteSmoke;
            btnHigh.BackColor = Color.WhiteSmoke;
            btnUrgent.BackColor = Color.WhiteSmoke;

            if (priority.Equals("Low", StringComparison.OrdinalIgnoreCase))
            {
                btnLow.BackColor = Color.Moccasin;
                selectedPriority = "Low";
            }
            else if (priority.Equals("High", StringComparison.OrdinalIgnoreCase))
            {
                btnHigh.BackColor = Color.Moccasin;
                selectedPriority = "High";
            }
            else if (priority.Equals("Urgent", StringComparison.OrdinalIgnoreCase))
            {
                btnUrgent.BackColor = Color.Moccasin;
                selectedPriority = "Urgent";
            }
            else
            {
                btnMedium.BackColor = Color.Moccasin;
                selectedPriority = "Medium";
            }
        }

        private void LoadTaskForEdit(int taskId)
        {
            this.Text = "Edit Personal Task";
            btnSave.Text = "Update";

            try
            {
                using (SqlConnection conn = DbHelper.GetConnection())
                {
                    string query = @"SELECT Title, Description, Priority, Status, Deadline, RemindOneDayBefore 
                                     FROM Tasks 
                                     WHERE TaskID = @TaskID";

                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@TaskID", taskId);
                        conn.Open();

                        using (SqlDataReader r = cmd.ExecuteReader())
                        {
                            if (r.Read())
                            {
                                txtTitle.Text = r["Title"].ToString();
                                txtTitle.ForeColor = Color.Black;

                                if (r["Description"] != DBNull.Value && !string.IsNullOrWhiteSpace(r["Description"].ToString()))
                                {
                                    txtdescripition.Text = r["Description"].ToString();
                                    txtdescripition.ForeColor = Color.Black;
                                }

                                string priority = r["Priority"] != DBNull.Value ? r["Priority"].ToString() : "Medium";
                                SetPrioritySelection(priority);

                                string status = r["Status"] != DBNull.Value ? r["Status"].ToString() : "To Do";
                                int idx = cmbStatus.FindStringExact(status);
                                if (idx >= 0) cmbStatus.SelectedIndex = idx;

                                if (r["Deadline"] != DBNull.Value)
                                    dtpDeadline.Value = Convert.ToDateTime(r["Deadline"]);

                                chkRemind.Checked = r["RemindOneDayBefore"] != DBNull.Value && Convert.ToBoolean(r["RemindOneDayBefore"]);
                            }
                        }
                    }
                }
            }
            catch (SqlException ex)
            {
                MessageBox.Show("Error loading task details: " + ex.Message, "Database Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void PriorityButton_Click(object sender, EventArgs e)
        {
            Button clickedBtn = (Button)sender;
            SetPrioritySelection(clickedBtn.Text);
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
                    string query;
                    if (editTaskId.HasValue)
                    {
                        query = @"UPDATE Tasks 
                                  SET Title = @Title,
                                      Description = @Description,
                                      Priority = @Priority,
                                      Status = @Status,
                                      Deadline = @Deadline,
                                      RemindOneDayBefore = @Remind
                                  WHERE TaskID = @TaskID";
                    }
                    else
                    {
                        query = @"INSERT INTO Tasks (Title, Description, Priority, Status, Deadline, RemindOneDayBefore, ProjectID, AssignedTo)
                                  VALUES (@Title, @Description, @Priority, @Status, @Deadline, @Remind, NULL, @UserID)";
                    }

                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@Title", title);
                        cmd.Parameters.AddWithValue("@Description", string.IsNullOrEmpty(description) ? (object)DBNull.Value : description);
                        cmd.Parameters.AddWithValue("@Priority", selectedPriority);
                        cmd.Parameters.AddWithValue("@Status", status);
                        cmd.Parameters.AddWithValue("@Deadline", deadline);
                        cmd.Parameters.AddWithValue("@Remind", remind);

                        if (editTaskId.HasValue)
                            cmd.Parameters.AddWithValue("@TaskID", editTaskId.Value);
                        else
                            cmd.Parameters.AddWithValue("@UserID", DbHelper.CurrentUserID);

                        conn.Open();
                        cmd.ExecuteNonQuery();
                    }
                }

                string msg = editTaskId.HasValue ? "The task has been updated successfully!" : "The task has been saved successfully!";
                MessageBox.Show(msg, "Success", MessageBoxButtons.OK, MessageBoxIcon.Information);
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