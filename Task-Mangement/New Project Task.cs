using Microsoft.Data.SqlClient;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace Task_Mangement
{
    public partial class New_Project_Task : Form
    {
        private readonly int? editTaskId = null;
        private string selectedPriority = "Medium";
        private const string TitlePlaceholder = "Review lecture notes";
        private const string DescPlaceholder = "Chapters 4 and 5 before the quiz";

        private class ComboItem
        {
            public int ID { get; set; }
            public string Name { get; set; }
            public override string ToString() => Name;
        }

        public New_Project_Task()
        {
            InitializeComponent();
            SetupFormDefaults();
            LoadUserProjects();
        }

        public New_Project_Task(int taskId)
        {
            this.editTaskId = taskId;
            InitializeComponent();
            SetupFormDefaults();
            LoadUserProjects();
            LoadTaskForEdit(taskId);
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

            // تفعيل الـ Placeholder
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

        // تحميل المشاريع اللي المستخدم Owner أو Member فيها
        private void LoadUserProjects()
        {
            comProject.Items.Clear();
            comProject.Items.Add(new ComboItem { ID = 0, Name = "Select" });

            try
            {
                using (SqlConnection conn = DbHelper.GetConnection())
                {
                    string query = @"SELECT DISTINCT P.ProjectID, P.ProjectName
                                     FROM Projects P
                                     LEFT JOIN ProjectMembers PM ON P.ProjectID = PM.ProjectID
                                     WHERE P.OwnerID = @UserID OR PM.UserID = @UserID
                                     ORDER BY P.ProjectName ASC";

                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@UserID", DbHelper.CurrentUserID);
                        conn.Open();
                        using (SqlDataReader r = cmd.ExecuteReader())
                        {
                            while (r.Read())
                            {
                                comProject.Items.Add(new ComboItem
                                {
                                    ID = Convert.ToInt32(r["ProjectID"]),
                                    Name = r["ProjectName"].ToString()
                                });
                            }
                        }
                    }
                }
            }
            catch (SqlException ex)
            {
                MessageBox.Show("Error loading projects: " + ex.Message, "Database Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }

            comProject.SelectedIndex = 0;
            ResetMembersCombo();
        }

        private void ResetMembersCombo()
        {
            comboBox2.Items.Clear();
            comboBox2.Items.Add(new ComboItem { ID = 0, Name = "Select" });
            comboBox2.SelectedIndex = 0;
        }

        // تحميل أعضاء المشروع المختار (بما فيهم الـ Owner)
        private void ComProject_SelectedIndexChanged(object sender, EventArgs e)
        {
            ResetMembersCombo();

            if (!(comProject.SelectedItem is ComboItem selectedProject) || selectedProject.ID == 0)
                return;

            try
            {
                using (SqlConnection conn = DbHelper.GetConnection())
                {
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
                        cmd.Parameters.AddWithValue("@ProjectID", selectedProject.ID);
                        conn.Open();
                        using (SqlDataReader r = cmd.ExecuteReader())
                        {
                            while (r.Read())
                            {
                                comboBox2.Items.Add(new ComboItem
                                {
                                    ID = Convert.ToInt32(r["UserID"]),
                                    Name = r["FullName"].ToString()
                                });
                            }
                        }
                    }
                }
            }
            catch (SqlException ex)
            {
                MessageBox.Show("Error loading project members: " + ex.Message, "Database Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }

            comboBox2.SelectedIndex = 0;
        }

        // تحميل بيانات المهمة في وضع التعديل
        private void LoadTaskForEdit(int taskId)
        {
            this.Text = "Edit Project Task";
            btnSave.Text = "Update";

            try
            {
                using (SqlConnection conn = DbHelper.GetConnection())
                {
                    string query = @"SELECT Title, Description, Priority, Status, Deadline, RemindOneDayBefore, ProjectID, AssignedTo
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
                                int statusIdx = cmbStatus.FindStringExact(status);
                                if (statusIdx >= 0) cmbStatus.SelectedIndex = statusIdx;

                                if (r["Deadline"] != DBNull.Value)
                                    dtpDeadline.Value = Convert.ToDateTime(r["Deadline"]);

                                chkRemind.Checked = r["RemindOneDayBefore"] != DBNull.Value && Convert.ToBoolean(r["RemindOneDayBefore"]);

                                // تحديد المشروع في الـ ComboBox (سيستدعي تلقائياً تحميل الأعضاء)
                                int projectId = r["ProjectID"] != DBNull.Value ? Convert.ToInt32(r["ProjectID"]) : 0;
                                for (int i = 0; i < comProject.Items.Count; i++)
                                {
                                    if (comProject.Items[i] is ComboItem item && item.ID == projectId)
                                    {
                                        comProject.SelectedIndex = i;
                                        break;
                                    }
                                }

                                // تحديد العضو المكلف بالمهمة
                                int assignedTo = r["AssignedTo"] != DBNull.Value ? Convert.ToInt32(r["AssignedTo"]) : 0;
                                for (int i = 0; i < comboBox2.Items.Count; i++)
                                {
                                    if (comboBox2.Items[i] is ComboItem member && member.ID == assignedTo)
                                    {
                                        comboBox2.SelectedIndex = i;
                                        break;
                                    }
                                }
                            }
                        }
                    }
                }
            }
            catch (SqlException ex)
            {
                MessageBox.Show("Error loading project task details: " + ex.Message, "Database Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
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

            try
            {
                using (SqlConnection conn = DbHelper.GetConnection())
                {
                    conn.Open();

                    if (editTaskId.HasValue)
                    {
                        // تحديث بيانات المهمة الموجودة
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
                            cmd.Parameters.AddWithValue("@ProjectID", selectedProject.ID);
                            cmd.Parameters.AddWithValue("@AssignedTo", assignedUser.ID);
                            cmd.Parameters.AddWithValue("@TaskID", editTaskId.Value);

                            cmd.ExecuteNonQuery();
                        }
                    }
                    else
                    {
                        // إضافة مهمة جديدة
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
                            cmd.Parameters.AddWithValue("@ProjectID", selectedProject.ID);
                            cmd.Parameters.AddWithValue("@AssignedTo", assignedUser.ID);

                            cmd.ExecuteNonQuery();
                        }

                        // إرسال إشعار تلقائي للعضو عند الإنشاء
                        if (assignedUser.ID != DbHelper.CurrentUserID)
                        {
                            string senderName = string.IsNullOrWhiteSpace(DbHelper.CurrentFullName) ? "Someone" : DbHelper.CurrentFullName;
                            string notifTitle = $"{senderName} assigned you a task";
                            string notifDetails = $"\"{title}\" · {selectedPriority} priority · due {deadline:MMM d}";

                            string insertNotifQuery = @"INSERT INTO Notifications (UserID, Title, Details, Category, IsRead, CreatedAt)
                                                        VALUES (@UserID, @Title, @Details, 'Assigned', 0, GETDATE())";

                            using (SqlCommand notifCmd = new SqlCommand(insertNotifQuery, conn))
                            {
                                notifCmd.Parameters.AddWithValue("@UserID", assignedUser.ID);
                                notifCmd.Parameters.AddWithValue("@Title", notifTitle);
                                notifCmd.Parameters.AddWithValue("@Details", notifDetails);
                                notifCmd.ExecuteNonQuery();
                            }
                        }
                    }
                }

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
        }

        private void btnCancel_Click(object sender, EventArgs e)
        {
            this.DialogResult = DialogResult.Cancel;
            this.Close();
        }

        private void lblpriority_Click(object sender, EventArgs e) { }
        private void New_Project_Task_Load(object sender, EventArgs e) { }
    }
}