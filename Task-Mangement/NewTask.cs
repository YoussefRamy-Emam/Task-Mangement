using Microsoft.Data.SqlClient;
using System;
using System.ComponentModel;
using System.Drawing;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Task_Mangement
{
    public partial class NewTask : Form
    {
        private readonly int? editTaskId = null;
        private string selectedPriority = "Medium";
        private CancellationTokenSource _cts;

        private const string TitlePlaceholder = "Review lecture notes";
        private const string DescPlaceholder = "Chapters 4 and 5 before the quiz";

        private class TaskEditPayload
        {
            public string Title { get; set; }
            public string Description { get; set; }
            public string Priority { get; set; }
            public string Status { get; set; }
            public DateTime? Deadline { get; set; }
            public bool RemindOneDayBefore { get; set; }
        }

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
            _ = LoadTaskForEditAsync(taskId);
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

        private async Task LoadTaskForEditAsync(int taskId)
        {
            _cts?.Cancel();
            _cts?.Dispose();
            _cts = new CancellationTokenSource();
            CancellationToken token = _cts.Token;

            this.Text = "Edit Personal Task";
            btnSave.Text = "Update";
            btnSave.Enabled = false;

            try
            {
                TaskEditPayload payload = await Task.Run(() =>
                {
                    token.ThrowIfCancellationRequested();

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
                                    return new TaskEditPayload
                                    {
                                        Title = r["Title"].ToString(),
                                        Description = r["Description"] != DBNull.Value ? r["Description"].ToString() : "",
                                        Priority = r["Priority"] != DBNull.Value ? r["Priority"].ToString() : "Medium",
                                        Status = r["Status"] != DBNull.Value ? r["Status"].ToString() : "To Do",
                                        Deadline = r["Deadline"] != DBNull.Value ? (DateTime?)Convert.ToDateTime(r["Deadline"]) : null,
                                        RemindOneDayBefore = r["RemindOneDayBefore"] != DBNull.Value && Convert.ToBoolean(r["RemindOneDayBefore"])
                                    };
                                }
                            }
                        }
                    }

                    return null;
                }, token);

                if (token.IsCancellationRequested || this.IsDisposed || payload == null) return;

                txtTitle.Text = payload.Title;
                txtTitle.ForeColor = Color.Black;

                if (!string.IsNullOrWhiteSpace(payload.Description))
                {
                    txtdescripition.Text = payload.Description;
                    txtdescripition.ForeColor = Color.Black;
                }

                SetPrioritySelection(payload.Priority);

                int idx = cmbStatus.FindStringExact(payload.Status);
                if (idx >= 0) cmbStatus.SelectedIndex = idx;

                if (payload.Deadline.HasValue)
                    dtpDeadline.Value = payload.Deadline.Value;

                chkRemind.Checked = payload.RemindOneDayBefore;
            }
            catch (OperationCanceledException) { }
            catch (SqlException ex)
            {
                if (!this.IsDisposed)
                    MessageBox.Show("Error loading task details: " + ex.Message, "Database Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                if (!this.IsDisposed)
                    btnSave.Enabled = true;
            }
        }

        private void PriorityButton_Click(object sender, EventArgs e)
        {
            Button clickedBtn = (Button)sender;
            SetPrioritySelection(clickedBtn.Text);
        }

        private async void btnSave_Click(object sender, EventArgs e)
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

            btnSave.Enabled = false;
            string originalText = btnSave.Text;
            btnSave.Text = editTaskId.HasValue ? "Updating..." : "Saving...";

            try
            {
                await Task.Run(() =>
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
                });

                string msg = editTaskId.HasValue ? "The task has been updated successfully!" : "The task has been saved successfully!";
                MessageBox.Show(msg, "Success", MessageBoxButtons.OK, MessageBoxIcon.Information);
                this.DialogResult = DialogResult.OK;
                this.Close();
            }
            catch (SqlException ex)
            {
                MessageBox.Show("Database error while saving task: " + ex.Message, "Database Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                if (!this.IsDisposed)
                {
                    btnSave.Text = originalText;
                    btnSave.Enabled = true;
                }
            }
        }

        private void btnCancel_Click(object sender, EventArgs e)
        {
            _cts?.Cancel();
            this.DialogResult = DialogResult.Cancel;
            this.Close();
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            _cts?.Cancel();
            _cts?.Dispose();
            base.OnFormClosing(e);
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