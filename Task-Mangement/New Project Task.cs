using Microsoft.Data.SqlClient;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Task_Mangement
{
    public partial class New_Project_Task : Form
    {
        private readonly int? editTaskId = null;
        private string selectedPriority = "Medium";
        private bool _isLoadingData = false;
        private CancellationTokenSource _cts;

        private const string TitlePlaceholder = "Review lecture notes";
        private const string DescPlaceholder = "Chapters 4 and 5 before the quiz";

        private class ComboItem
        {
            public int ID { get; set; }
            public string Name { get; set; }
            public override string ToString() => Name;
        }

        private class EditTaskPayload
        {
            public string Title { get; set; }
            public string Description { get; set; }
            public string Priority { get; set; }
            public string Status { get; set; }
            public DateTime? Deadline { get; set; }
            public bool RemindOneDayBefore { get; set; }
            public int ProjectID { get; set; }
            public int AssignedTo { get; set; }
        }

        public New_Project_Task()
        {
            InitializeComponent();
            SetupFormDefaults();
            _ = InitializeFormAsync();
        }

        public New_Project_Task(int taskId)
        {
            this.editTaskId = taskId;
            InitializeComponent();
            SetupFormDefaults();
            this.Text = "Edit Project Task";
            btnSave.Text = "Update";
            _ = InitializeFormAsync();
        }

        private void SetupFormDefaults()
        {
            this.StartPosition = FormStartPosition.CenterParent;
            this.FormBorderStyle = FormBorderStyle.FixedDialog;
            this.MaximizeBox = false;

            comProject.DropDownStyle = ComboBoxStyle.DropDownList;
            comboBox2.DropDownStyle = ComboBoxStyle.DropDownList;
            cmbStatus.DropDownStyle = ComboBoxStyle.DropDownList;

            cmbStatus.Items.Clear();
            cmbStatus.Items.AddRange(new object[] { "To Do", "In Progress", "Done" });
            cmbStatus.SelectedIndex = 0;

            SetPrioritySelection("Medium");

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

            comProject.SelectedIndexChanged += ComProject_SelectedIndexChanged;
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

        private async Task InitializeFormAsync()
        {
            _cts?.Cancel();
            _cts?.Dispose();
            _cts = new CancellationTokenSource();
            CancellationToken token = _cts.Token;

            _isLoadingData = true;
            btnSave.Enabled = false;

            try
            {
                var data = await Task.Run(() =>
                {
                    token.ThrowIfCancellationRequested();
                    var projects = new List<ComboItem>();
                    EditTaskPayload taskDetails = null;
                    var members = new List<ComboItem>();

                    using (SqlConnection conn = DbHelper.GetConnection())
                    {
                        conn.Open();

                        string projQuery = @"SELECT DISTINCT P.ProjectID, P.ProjectName
                                             FROM Projects P
                                             LEFT JOIN ProjectMembers PM ON P.ProjectID = PM.ProjectID
                                             WHERE P.OwnerID = @UserID OR PM.UserID = @UserID
                                             ORDER BY P.ProjectName ASC";

                        using (SqlCommand cmd = new SqlCommand(projQuery, conn))
                        {
                            cmd.Parameters.AddWithValue("@UserID", DbHelper.CurrentUserID);
                            using (SqlDataReader r = cmd.ExecuteReader())
                            {
                                while (r.Read())
                                {
                                    projects.Add(new ComboItem
                                    {
                                        ID = Convert.ToInt32(r["ProjectID"]),
                                        Name = r["ProjectName"].ToString()
                                    });
                                }
                            }
                        }

                        if (editTaskId.HasValue)
                        {
                            string taskQuery = @"SELECT Title, Description, Priority, Status, Deadline, RemindOneDayBefore, ProjectID, AssignedTo
                                                 FROM Tasks
                                                 WHERE TaskID = @TaskID";

                            using (SqlCommand cmd = new SqlCommand(taskQuery, conn))
                            {
                                cmd.Parameters.AddWithValue("@TaskID", editTaskId.Value);
                                using (SqlDataReader r = cmd.ExecuteReader())
                                {
                                    if (r.Read())
                                    {
                                        taskDetails = new EditTaskPayload
                                        {
                                            Title = r["Title"].ToString(),
                                            Description = r["Description"] != DBNull.Value ? r["Description"].ToString() : "",
                                            Priority = r["Priority"] != DBNull.Value ? r["Priority"].ToString() : "Medium",
                                            Status = r["Status"] != DBNull.Value ? r["Status"].ToString() : "To Do",
                                            Deadline = r["Deadline"] != DBNull.Value ? (DateTime?)Convert.ToDateTime(r["Deadline"]) : null,
                                            RemindOneDayBefore = r["RemindOneDayBefore"] != DBNull.Value && Convert.ToBoolean(r["RemindOneDayBefore"]),
                                            ProjectID = r["ProjectID"] != DBNull.Value ? Convert.ToInt32(r["ProjectID"]) : 0,
                                            AssignedTo = r["AssignedTo"] != DBNull.Value ? Convert.ToInt32(r["AssignedTo"]) : 0
                                        };
                                    }
                                }
                            }

                            if (taskDetails != null && taskDetails.ProjectID > 0)
                            {
                                members = FetchProjectMembers(conn, taskDetails.ProjectID);
                            }
                        }
                    }

                    return (projects, taskDetails, members);
                }, token);

                if (token.IsCancellationRequested || this.IsDisposed) return;

                comProject.Items.Clear();
                comProject.Items.Add(new ComboItem { ID = 0, Name = "Select" });
                foreach (var p in data.projects)
                    comProject.Items.Add(p);
                comProject.SelectedIndex = 0;

                ResetMembersCombo();

                if (data.taskDetails != null)
                {
                    var t = data.taskDetails;
                    txtTitle.Text = t.Title;
                    txtTitle.ForeColor = Color.Black;

                    if (!string.IsNullOrWhiteSpace(t.Description))
                    {
                        txtdescripition.Text = t.Description;
                        txtdescripition.ForeColor = Color.Black;
                    }

                    SetPrioritySelection(t.Priority);

                    int statusIdx = cmbStatus.FindStringExact(t.Status);
                    if (statusIdx >= 0) cmbStatus.SelectedIndex = statusIdx;

                    if (t.Deadline.HasValue)
                        dtpDeadline.Value = t.Deadline.Value;

                    chkRemind.Checked = t.RemindOneDayBefore;

                    for (int i = 0; i < comProject.Items.Count; i++)
                    {
                        if (comProject.Items[i] is ComboItem item && item.ID == t.ProjectID)
                        {
                            comProject.SelectedIndex = i;
                            break;
                        }
                    }

                    foreach (var m in data.members)
                        comboBox2.Items.Add(m);

                    for (int i = 0; i < comboBox2.Items.Count; i++)
                    {
                        if (comboBox2.Items[i] is ComboItem member && member.ID == t.AssignedTo)
                        {
                            comboBox2.SelectedIndex = i;
                            break;
                        }
                    }
                }
            }
            catch (OperationCanceledException) { }
            catch (SqlException ex)
            {
                if (!this.IsDisposed)
                    MessageBox.Show("Error loading data: " + ex.Message, "Database Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                _isLoadingData = false;
                if (!this.IsDisposed)
                    btnSave.Enabled = true;
            }
        }

        private List<ComboItem> FetchProjectMembers(SqlConnection conn, int projectId)
        {
            var members = new List<ComboItem>();
            string query = @"SELECT DISTINCT U.UserID, U.FullName
                             FROM Users U
                             WHERE U.UserID IN (
                                 SELECT OwnerID FROM Projects WHERE ProjectID = @ProjectID
                                 UNION
                                 SELECT UserID FROM ProjectMembers WHERE ProjectID = @ProjectID
                             )
                             ORDER BY U.FullName ASC";

            using (SqlCommand cmd = new SqlCommand(query, conn))
            {
                cmd.Parameters.AddWithValue("@ProjectID", projectId);
                using (SqlDataReader r = cmd.ExecuteReader())
                {
                    while (r.Read())
                    {
                        members.Add(new ComboItem
                        {
                            ID = Convert.ToInt32(r["UserID"]),
                            Name = r["FullName"].ToString()
                        });
                    }
                }
            }
            return members;
        }

        private void ResetMembersCombo()
        {
            comboBox2.Items.Clear();
            comboBox2.Items.Add(new ComboItem { ID = 0, Name = "Select" });
            comboBox2.SelectedIndex = 0;
        }

        private async void ComProject_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (_isLoadingData) return;

            ResetMembersCombo();

            if (!(comProject.SelectedItem is ComboItem selectedProject) || selectedProject.ID == 0)
                return;

            int projectId = selectedProject.ID;

            try
            {
                List<ComboItem> members = await Task.Run(() =>
                {
                    using (SqlConnection conn = DbHelper.GetConnection())
                    {
                        conn.Open();
                        return FetchProjectMembers(conn, projectId);
                    }
                });

                if (this.IsDisposed) return;

                if (comProject.SelectedItem is ComboItem current && current.ID == projectId)
                {
                    foreach (var m in members)
                        comboBox2.Items.Add(m);
                    comboBox2.SelectedIndex = 0;
                }
            }
            catch (SqlException ex)
            {
                if (!this.IsDisposed)
                    MessageBox.Show("Error loading project members: " + ex.Message, "Database Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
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

            if (!(comProject.SelectedItem is ComboItem selectedProject) || selectedProject.ID == 0)
            {
                MessageBox.Show("Please select a project.", "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                comProject.Focus();
                return;
            }

            if (!(comboBox2.SelectedItem is ComboItem assignedUser) || assignedUser.ID == 0)
            {
                MessageBox.Show("Please select a team member to assign this task to.", "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                comboBox2.Focus();
                return;
            }

            string description = txtdescripition.Text.Trim();
            if (description == DescPlaceholder)
                description = "";

            string status = cmbStatus.SelectedItem != null ? cmbStatus.SelectedItem.ToString() : "To Do";
            DateTime deadline = dtpDeadline.Value.Date;
            bool remind = chkRemind.Checked;
            int projectId = selectedProject.ID;
            int assignedUserId = assignedUser.ID;

            btnSave.Enabled = false;
            string originalText = btnSave.Text;
            btnSave.Text = editTaskId.HasValue ? "Updating..." : "Saving...";

            try
            {
                await Task.Run(() =>
                {
                    using (SqlConnection conn = DbHelper.GetConnection())
                    {
                        conn.Open();

                        if (editTaskId.HasValue)
                        {
                            string updateTaskQuery = @"UPDATE Tasks
                                                       SET Title = @Title,
                                                           Description = @Description,
                                                           Priority = @Priority,
                                                           Status = @Status,
                                                           Deadline = @Deadline,
                                                           RemindOneDayBefore = @Remind,
                                                           ProjectID = @ProjectID,
                                                           AssignedTo = @AssignedTo
                                                       WHERE TaskID = @TaskID";

                            using (SqlCommand cmd = new SqlCommand(updateTaskQuery, conn))
                            {
                                cmd.Parameters.AddWithValue("@Title", title);
                                cmd.Parameters.AddWithValue("@Description", string.IsNullOrEmpty(description) ? (object)DBNull.Value : description);
                                cmd.Parameters.AddWithValue("@Priority", selectedPriority);
                                cmd.Parameters.AddWithValue("@Status", status);
                                cmd.Parameters.AddWithValue("@Deadline", deadline);
                                cmd.Parameters.AddWithValue("@Remind", remind);
                                cmd.Parameters.AddWithValue("@ProjectID", projectId);
                                cmd.Parameters.AddWithValue("@AssignedTo", assignedUserId);
                                cmd.Parameters.AddWithValue("@TaskID", editTaskId.Value);

                                cmd.ExecuteNonQuery();
                            }
                        }
                        else
                        {
                            string insertTaskQuery = @"INSERT INTO Tasks (Title, Description, Priority, Status, Deadline, RemindOneDayBefore, ProjectID, AssignedTo)
                                                       VALUES (@Title, @Description, @Priority, @Status, @Deadline, @Remind, @ProjectID, @AssignedTo)";

                            using (SqlCommand cmd = new SqlCommand(insertTaskQuery, conn))
                            {
                                cmd.Parameters.AddWithValue("@Title", title);
                                cmd.Parameters.AddWithValue("@Description", string.IsNullOrEmpty(description) ? (object)DBNull.Value : description);
                                cmd.Parameters.AddWithValue("@Priority", selectedPriority);
                                cmd.Parameters.AddWithValue("@Status", status);
                                cmd.Parameters.AddWithValue("@Deadline", deadline);
                                cmd.Parameters.AddWithValue("@Remind", remind);
                                cmd.Parameters.AddWithValue("@ProjectID", projectId);
                                cmd.Parameters.AddWithValue("@AssignedTo", assignedUserId);

                                cmd.ExecuteNonQuery();
                            }
                        }

                        // إدراج إشعار في قاعدة البيانات في حالتي الإضافة أو التعديل وإسناد المهمة لعضو آخر
                        if (assignedUserId != DbHelper.CurrentUserID)
                        {
                            string senderName = string.IsNullOrWhiteSpace(DbHelper.CurrentFullName) ? "Someone" : DbHelper.CurrentFullName;
                            string notifTitle = editTaskId.HasValue
                                ? $"{senderName} assigned/updated a task for you"
                                : $"{senderName} assigned you a task";
                            string notifDetails = $"\"{title}\" · {selectedPriority} priority · due {deadline:MMM d}";

                            string insertNotifQuery = @"INSERT INTO Notifications (UserID, Title, Details, Category, IsRead, CreatedAt)
                                                        VALUES (@UserID, @Title, @Details, 'Assigned', 0, GETDATE())";

                            using (SqlCommand notifCmd = new SqlCommand(insertNotifQuery, conn))
                            {
                                notifCmd.Parameters.AddWithValue("@UserID", assignedUserId);
                                notifCmd.Parameters.AddWithValue("@Title", notifTitle);
                                notifCmd.Parameters.AddWithValue("@Details", notifDetails);
                                notifCmd.ExecuteNonQuery();
                            }
                        }
                    }
                });

                // بث التحديث لحظياً عبر TCP للسيرفر وباقي الفريق (في حالتي الإنشاء والتعديل)
                string actionLabel = editTaskId.HasValue ? "Task Updated / Reassigned" : "New Task Assigned";
                await NetworkClientManager.SendEventAsync(
                    "TASK_ASSIGNED",
                    0,
                    actionLabel,
                    $"\"{title}\" ({selectedPriority} priority · due {deadline:MMM d})"
                );

                string successMsg = editTaskId.HasValue
                    ? "The project task has been updated successfully!"
                    : "The project task has been saved successfully!";
                MessageBox.Show(successMsg, "Success", MessageBoxButtons.OK, MessageBoxIcon.Information);
                this.DialogResult = DialogResult.OK;
                this.Close();
            }
            catch (SqlException ex)
            {
                MessageBox.Show("Database error while saving project task: " + ex.Message, "Database Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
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

        private void lblpriority_Click(object sender, EventArgs e) { }
        private void New_Project_Task_Load(object sender, EventArgs e) { }
    }
}