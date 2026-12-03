using Microsoft.Data.SqlClient;
using System;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Windows.Forms;

namespace Task_Mangement
{
    public partial class Dashboard : Form
    {
        // توسيع عمود Action لـ 23% عشان يشيل زرار ✓ Done جنب Edit و Delete براحة
        private readonly float[] colWidths = { 21f, 13f, 9f, 11f, 13f, 10f, 23f };

        public Dashboard()
        {
            InitializeComponent();
            plnMainDashboard.Resize += (s, e) => FixResponsiveLayout();
            lblDate.Text = DateTime.Now.ToString("dddd, MMM d yyyy");
            InitializeFilters();
            LoadDashboardData();
        }

        private void FixResponsiveLayout()
        {
            plnMainDashboard.AutoScroll = true;

            int margin = 16;
            int w = plnMainDashboard.ClientSize.Width - (margin * 2);
            if (w <= 0) return;

            btnNewTask.Left = margin + w - btnNewTask.Width;

            panel6.Location = new Point(margin, 95);
            panel6.Width = w;
            lblTimeNotif.Left = panel6.Width - lblTimeNotif.Width - 15;

            tableLayoutPanel1.Anchor = AnchorStyles.Top | AnchorStyles.Left;
            tableLayoutPanel1.Location = new Point(margin, 148);
            tableLayoutPanel1.Size = new Size(w, 112);

            tableLayoutFilters.Anchor = AnchorStyles.Top | AnchorStyles.Left;
            tableLayoutFilters.Location = new Point(margin, 272);
            tableLayoutFilters.Size = new Size(w, 72);

            tableLayoutPanel2.Anchor = AnchorStyles.Top | AnchorStyles.Left;
            tableLayoutPanel2.Location = new Point(margin, 355);
            tableLayoutPanel2.Size = new Size(w, 34);

            tableLayoutPanel3.Anchor = AnchorStyles.Top | AnchorStyles.Left;
            tableLayoutPanel3.Location = new Point(margin, 389);
            tableLayoutPanel3.Width = w;
            tableLayoutPanel3.MinimumSize = new Size(w, 0);
            tableLayoutPanel3.MaximumSize = new Size(w, 0);

            ApplyUniformColumns(tableLayoutPanel2);
            ApplyUniformColumns(tableLayoutPanel3);
            BuildDynamicTableHeader();
        }

        private void ApplyUniformColumns(TableLayoutPanel tlp)
        {
            tlp.ColumnCount = 7;
            tlp.ColumnStyles.Clear();
            for (int i = 0; i < colWidths.Length; i++)
            {
                tlp.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, colWidths[i]));
            }
        }

        private void BuildDynamicTableHeader()
        {
            tableLayoutPanel2.Controls.Clear();
            string[] headers = { "Title", "Project", "Priority", "Status", "Assigned To", "Deadline", "Action" };

            for (int i = 0; i < headers.Length; i++)
            {
                Label lblHeader = new Label
                {
                    Text = headers[i],
                    Dock = DockStyle.Fill,
                    Font = new Font("Segoe UI", 9.8F, FontStyle.Bold),
                    ForeColor = Color.FromArgb(71, 85, 105),
                    TextAlign = ContentAlignment.MiddleLeft,
                    Padding = new Padding(6, 0, 0, 0),
                    Margin = new Padding(0)
                };
                tableLayoutPanel2.Controls.Add(lblHeader, i, 0);
            }
        }

        private void InitializeFilters()
        {
            cmbPriority.Items.Clear();
            cmbPriority.Items.AddRange(new object[] { "All", "Urgent", "High", "Medium", "Low" });
            cmbPriority.SelectedIndex = 0;

            cmbStatus.Items.Clear();
            cmbStatus.Items.AddRange(new object[] { "All", "To Do", "In Progress", "Done" });
            cmbStatus.SelectedIndex = 0;

            cmbDeadline.Items.Clear();
            cmbDeadline.Items.AddRange(new object[] { "All", "Overdue", "Today", "Upcoming" });
            cmbDeadline.SelectedIndex = 0;

            cmbProject.Items.Clear();
            cmbProject.Items.Add("All");
            cmbProject.Items.Add("None(Personal)");

            try
            {
                using (SqlConnection conn = DbHelper.GetConnection())
                {
                    conn.Open();
                    string q = @"SELECT DISTINCT P.ProjectName 
                                 FROM Projects P
                                 LEFT JOIN ProjectMembers PM ON P.ProjectID = PM.ProjectID
                                 WHERE P.OwnerID = @UserID OR PM.UserID = @UserID";
                    using (SqlCommand cmd = new SqlCommand(q, conn))
                    {
                        cmd.Parameters.AddWithValue("@UserID", DbHelper.CurrentUserID);
                        using (SqlDataReader r = cmd.ExecuteReader())
                        {
                            while (r.Read())
                                cmbProject.Items.Add(r["ProjectName"].ToString());
                        }
                    }
                }
            }
            catch { }

            cmbProject.SelectedIndex = 0;

            textBoxSearch.TextChanged += (s, e) => LoadTasksTable();
            cmbPriority.SelectedIndexChanged += (s, e) => LoadTasksTable();
            cmbStatus.SelectedIndexChanged += (s, e) => LoadTasksTable();
            cmbProject.SelectedIndexChanged += (s, e) => LoadTasksTable();
            cmbDeadline.SelectedIndexChanged += (s, e) => LoadTasksTable();
        }

        public void LoadDashboardData()
        {
            LoadLatestNotification();
            LoadSummaryCards();
            LoadTasksTable();
        }

        private void LoadLatestNotification()
        {
            try
            {
                using (SqlConnection conn = DbHelper.GetConnection())
                {
                    string query = @"SELECT TOP 1 Title, Details, CreatedAt 
                                     FROM Notifications 
                                     WHERE UserID = @UserID 
                                     ORDER BY CreatedAt DESC";
                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@UserID", DbHelper.CurrentUserID);
                        conn.Open();
                        using (SqlDataReader reader = cmd.ExecuteReader())
                        {
                            if (reader.Read())
                            {
                                panel6.Visible = true;
                                lblMessageNotif.Text = "●  " + reader["Title"].ToString() + " - " + reader["Details"].ToString();
                                lblTimeNotif.Text = Convert.ToDateTime(reader["CreatedAt"]).ToString("MMM dd, hh:mm tt");
                                lblTimeNotif.Left = panel6.Width - lblTimeNotif.Width - 15;
                            }
                            else
                            {
                                panel6.Visible = false;
                            }
                        }
                    }
                }
            }
            catch
            {
                panel6.Visible = false;
            }
        }

        private void LoadSummaryCards()
        {
            try
            {
                using (SqlConnection conn = DbHelper.GetConnection())
                {
                    string query = @"SELECT 
                                        COUNT(*) AS Total,
                                        SUM(CASE WHEN LOWER(Status) = 'in progress' THEN 1 ELSE 0 END) AS InProg,
                                        SUM(CASE WHEN LOWER(Status) = 'done' THEN 1 ELSE 0 END) AS DoneCount,
                                        SUM(CASE WHEN LOWER(Status) <> 'done' AND Deadline < CAST(GETDATE() AS DATE) THEN 1 ELSE 0 END) AS OverdueCount
                                     FROM Tasks
                                     WHERE AssignedTo = @UserID";

                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@UserID", DbHelper.CurrentUserID);
                        conn.Open();
                        using (SqlDataReader r = cmd.ExecuteReader())
                        {
                            if (r.Read())
                            {
                                int total = r["Total"] != DBNull.Value ? Convert.ToInt32(r["Total"]) : 0;
                                int inProg = r["InProg"] != DBNull.Value ? Convert.ToInt32(r["InProg"]) : 0;
                                int done = r["DoneCount"] != DBNull.Value ? Convert.ToInt32(r["DoneCount"]) : 0;
                                int overdue = r["OverdueCount"] != DBNull.Value ? Convert.ToInt32(r["OverdueCount"]) : 0;

                                label3.Text = total.ToString();
                                lblNumProgress.Text = inProg.ToString();
                                lblNumDone.Text = done.ToString();
                                label6.Text = overdue.ToString();

                                int percent = total > 0 ? (int)Math.Round((double)done / total * 100) : 0;
                                label8.Text = percent + "%";
                                pbCompletion.Value = Math.Min(100, Math.Max(0, percent));
                            }
                        }
                    }
                }
            }
            catch (SqlException ex)
            {
                MessageBox.Show("Error loading summary: " + ex.Message, "Database Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void LoadTasksTable()
        {
            tableLayoutPanel3.SuspendLayout();
            tableLayoutPanel3.Controls.Clear();
            tableLayoutPanel3.RowStyles.Clear();
            tableLayoutPanel3.RowCount = 0;
            tableLayoutPanel3.AutoSize = true;
            tableLayoutPanel3.CellBorderStyle = TableLayoutPanelCellBorderStyle.Single;
            ApplyUniformColumns(tableLayoutPanel3);

            try
            {
                using (SqlConnection conn = DbHelper.GetConnection())
                {
                    conn.Open();

                    // التحقق من وجود عمود Role في جدول ProjectMembers
                    bool hasRoleCol = false;
                    using (SqlCommand colCmd = new SqlCommand("SELECT COL_LENGTH('ProjectMembers', 'Role')", conn))
                    {
                        object colLen = colCmd.ExecuteScalar();
                        hasRoleCol = colLen != null && colLen != DBNull.Value;
                    }

                    string adminCheckExpr = hasRoleCol
                        ? @"CASE WHEN T.ProjectID IS NULL 
                                 OR P.OwnerID = @UserID 
                                 OR EXISTS (SELECT 1 FROM ProjectMembers PM WHERE PM.ProjectID = T.ProjectID AND PM.UserID = @UserID AND LOWER(ISNULL(PM.Role, '')) = 'admin')
                            THEN 1 ELSE 0 END"
                        : @"CASE WHEN T.ProjectID IS NULL OR P.OwnerID = @UserID THEN 1 ELSE 0 END";

                    string query = $@"SELECT T.TaskID, T.Title, T.ProjectID, P.OwnerID,
                                             ({adminCheckExpr}) AS CanManage,
                                             ISNULL(P.ProjectName, 'None(Personal)') AS ProjectName,
                                             T.Priority, T.Status, ISNULL(U.FullName, 'Unassigned') AS AssignedName, T.Deadline
                                      FROM Tasks T
                                      LEFT JOIN Projects P ON T.ProjectID = P.ProjectID
                                      LEFT JOIN Users U ON T.AssignedTo = U.UserID
                                      WHERE T.AssignedTo = @UserID";

                    string search = textBoxSearch.Text.Trim();
                    if (!string.IsNullOrEmpty(search) && search != "Search by title")
                        query += " AND T.Title LIKE @Search";

                    if (cmbPriority.SelectedItem != null && cmbPriority.SelectedItem.ToString() != "All")
                        query += " AND LOWER(T.Priority) = LOWER(@Priority)";

                    if (cmbStatus.SelectedItem != null && cmbStatus.SelectedItem.ToString() != "All")
                        query += " AND LOWER(T.Status) = LOWER(@Status)";

                    if (cmbProject.SelectedItem != null && cmbProject.SelectedItem.ToString() != "All")
                    {
                        if (cmbProject.SelectedItem.ToString() == "None(Personal)")
                            query += " AND T.ProjectID IS NULL";
                        else
                            query += " AND P.ProjectName = @ProjectName";
                    }

                    if (cmbDeadline.SelectedItem != null && cmbDeadline.SelectedItem.ToString() != "All")
                    {
                        string dl = cmbDeadline.SelectedItem.ToString();
                        if (dl == "Overdue")
                            query += " AND LOWER(T.Status) <> 'done' AND T.Deadline < CAST(GETDATE() AS DATE)";
                        else if (dl == "Today")
                            query += " AND T.Deadline = CAST(GETDATE() AS DATE)";
                        else if (dl == "Upcoming")
                            query += " AND T.Deadline > CAST(GETDATE() AS DATE)";
                    }

                    query += " ORDER BY T.Deadline ASC";

                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@UserID", DbHelper.CurrentUserID);
                        if (!string.IsNullOrEmpty(search) && search != "Search by title")
                            cmd.Parameters.AddWithValue("@Search", "%" + search + "%");
                        if (cmbPriority.SelectedItem != null && cmbPriority.SelectedItem.ToString() != "All")
                            cmd.Parameters.AddWithValue("@Priority", cmbPriority.SelectedItem.ToString());
                        if (cmbStatus.SelectedItem != null && cmbStatus.SelectedItem.ToString() != "All")
                            cmd.Parameters.AddWithValue("@Status", cmbStatus.SelectedItem.ToString());
                        if (cmbProject.SelectedItem != null && cmbProject.SelectedItem.ToString() != "All" && cmbProject.SelectedItem.ToString() != "None(Personal)")
                            cmd.Parameters.AddWithValue("@ProjectName", cmbProject.SelectedItem.ToString());

                        using (SqlDataReader r = cmd.ExecuteReader())
                        {
                            int rowIndex = 0;
                            while (r.Read())
                            {
                                int taskId = Convert.ToInt32(r["TaskID"]);
                                int? projectId = r["ProjectID"] != DBNull.Value ? (int?)Convert.ToInt32(r["ProjectID"]) : null;
                                bool canManage = Convert.ToInt32(r["CanManage"]) == 1;
                                string title = r["Title"].ToString();
                                string project = r["ProjectName"].ToString();
                                string priority = r["Priority"].ToString();
                                string status = r["Status"].ToString();
                                string assigned = r["AssignedName"].ToString();
                                string dueDate = r["Deadline"] != DBNull.Value
                                    ? Convert.ToDateTime(r["Deadline"]).ToString("MMM dd")
                                    : "No date";

                                AddTaskRow(rowIndex, taskId, projectId, canManage, title, project, priority, status, assigned, dueDate);
                                rowIndex++;
                            }
                        }
                    }
                }
            }
            catch (SqlException ex)
            {
                MessageBox.Show("Error loading tasks: " + ex.Message, "Database Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                tableLayoutPanel3.ResumeLayout();
            }
        }

        private void AddTaskRow(int row, int taskId, int? projectId, bool isAdminOrOwner, string title, string project, string priority, string status, string assigned, string dueDate)
        {
            tableLayoutPanel3.RowCount = row + 1;
            tableLayoutPanel3.RowStyles.Add(new RowStyle(SizeType.Absolute, 46F));

            tableLayoutPanel3.Controls.Add(CreateCellLabel(title), 0, row);
            tableLayoutPanel3.Controls.Add(CreateCellLabel(project), 1, row);
            tableLayoutPanel3.Controls.Add(CreateCellLabel(priority), 2, row);
            tableLayoutPanel3.Controls.Add(CreateCellLabel(status), 3, row);
            tableLayoutPanel3.Controls.Add(CreateCellLabel(assigned), 4, row);
            tableLayoutPanel3.Controls.Add(CreateCellLabel(dueDate), 5, row);

            FlowLayoutPanel actionPanel = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                BackColor = Color.White,
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = false,
                Padding = new Padding(3, 8, 0, 0),
                Margin = new Padding(0)
            };

            // 1. زرار التقدم في الحالة: To Do -> In Progress -> Done
            if (status.Equals("To Do", StringComparison.OrdinalIgnoreCase))
            {
                Button btnInProgress = new Button
                {
                    Text = "In Progress",
                    Size = new Size(74, 26),
                    BackColor = Color.FromArgb(219, 234, 254),
                    ForeColor = Color.FromArgb(30, 64, 175),
                    FlatStyle = FlatStyle.Flat,
                    Font = new Font("Segoe UI", 7.8F, FontStyle.Bold),
                    Margin = new Padding(0, 0, 4, 0),
                    Cursor = Cursors.Hand
                };
                btnInProgress.FlatAppearance.BorderColor = Color.FromArgb(147, 197, 253);
                btnInProgress.Click += (s, e) => AdvanceTaskStatus(taskId, title, "In Progress");
                actionPanel.Controls.Add(btnInProgress);
            }
            else if (status.Equals("In Progress", StringComparison.OrdinalIgnoreCase))
            {
                Button btnRowDone = new Button
                {
                    Text = "✓ Done",
                    Size = new Size(62, 26),
                    BackColor = Color.FromArgb(220, 252, 231),
                    ForeColor = Color.FromArgb(22, 101, 52),
                    FlatStyle = FlatStyle.Flat,
                    Font = new Font("Segoe UI", 8F, FontStyle.Bold),
                    Margin = new Padding(0, 0, 4, 0),
                    Cursor = Cursors.Hand
                };
                btnRowDone.FlatAppearance.BorderColor = Color.FromArgb(134, 239, 172);
                btnRowDone.Click += (s, e) => AdvanceTaskStatus(taskId, title, "Done");
                actionPanel.Controls.Add(btnRowDone);
            }

            // 2. زرار Edit (مسموح للمهام الشخصية، وللمشاريع للأدمن/الـ Owner فقط)
            bool isProjectTask = projectId.HasValue;

            Button btnRowEdit = new Button
            {
                Text = "Edit",
                Size = new Size(44, 26),
                BackColor = isAdminOrOwner ? Color.White : Color.FromArgb(241, 245, 249),
                ForeColor = isAdminOrOwner ? Color.Black : Color.Gray,
                Font = new Font("Segoe UI", 8.2F),
                Margin = new Padding(0, 0, 4, 0),
                Cursor = isAdminOrOwner ? Cursors.Hand : Cursors.No
            };
            btnRowEdit.Click += (s, e) => EditTask(taskId, isProjectTask, isAdminOrOwner);

            // 3. زرار Delete (مسموح للمهام الشخصية، وللمشاريع للأدمن/الـ Owner فقط)
            Button btnRowDelete = new Button
            {
                Text = "Delete",
                Size = new Size(52, 26),
                BackColor = isAdminOrOwner ? Color.White : Color.FromArgb(241, 245, 249),
                ForeColor = isAdminOrOwner ? Color.Black : Color.Gray,
                Font = new Font("Segoe UI", 8.2F),
                Margin = new Padding(0),
                Cursor = isAdminOrOwner ? Cursors.Hand : Cursors.No
            };
            btnRowDelete.Click += (s, e) => DeleteTask(taskId, title, isProjectTask, isAdminOrOwner);

            actionPanel.Controls.Add(btnRowEdit);
            actionPanel.Controls.Add(btnRowDelete);
            tableLayoutPanel3.Controls.Add(actionPanel, 6, row);
        }

        private void AdvanceTaskStatus(int taskId, string title, string newStatus)
        {
            try
            {
                using (SqlConnection conn = DbHelper.GetConnection())
                {
                    conn.Open();

                    string updateQuery = "UPDATE Tasks SET Status = @Status WHERE TaskID = @TaskID";
                    using (SqlCommand cmd = new SqlCommand(updateQuery, conn))
                    {
                        cmd.Parameters.AddWithValue("@Status", newStatus);
                        cmd.Parameters.AddWithValue("@TaskID", taskId);
                        cmd.ExecuteNonQuery();
                    }

                    // إرسال إشعار لأعضاء المشروع عند إتمام المهمة (Done)
                    if (newStatus.Equals("Done", StringComparison.OrdinalIgnoreCase))
                    {
                        int? projectId = null;
                        using (SqlCommand projCmd = new SqlCommand("SELECT ProjectID FROM Tasks WHERE TaskID = @TaskID", conn))
                        {
                            projCmd.Parameters.AddWithValue("@TaskID", taskId);
                            object res = projCmd.ExecuteScalar();
                            if (res != null && res != DBNull.Value)
                                projectId = Convert.ToInt32(res);
                        }

                        if (projectId.HasValue)
                        {
                            string senderName = string.IsNullOrWhiteSpace(DbHelper.CurrentFullName) ? "A team member" : DbHelper.CurrentFullName;
                            string notifyMembersQuery = @"INSERT INTO Notifications (UserID, Title, Details, Category, IsRead, CreatedAt)
                                                          SELECT DISTINCT MemberID, @Title, @Details, 'Completed', 0, GETDATE()
                                                          FROM (
                                                              SELECT OwnerID AS MemberID FROM Projects WHERE ProjectID = @ProjectID
                                                              UNION
                                                              SELECT UserID AS MemberID FROM ProjectMembers WHERE ProjectID = @ProjectID
                                                          ) AllMembers
                                                          WHERE MemberID <> @CurrentUserID";

                            using (SqlCommand notifCmd = new SqlCommand(notifyMembersQuery, conn))
                            {
                                notifCmd.Parameters.AddWithValue("@Title", $"{senderName} completed a task");
                                notifCmd.Parameters.AddWithValue("@Details", $"\"{title}\" is now Done");
                                notifCmd.Parameters.AddWithValue("@ProjectID", projectId.Value);
                                notifCmd.Parameters.AddWithValue("@CurrentUserID", DbHelper.CurrentUserID);
                                notifCmd.ExecuteNonQuery();
                            }
                        }
                    }
                }

                LoadDashboardData();
            }
            catch (SqlException ex)
            {
                MessageBox.Show("Error updating task status: " + ex.Message, "Database Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void EditTask(int taskId, bool isProjectTask, bool isAdminOrOwner)
        {
            if (isProjectTask && !isAdminOrOwner)
            {
                MessageBox.Show("Only the project Admin/Owner can edit project tasks.", "Access Denied", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (isProjectTask)
            {
                New_Project_Task editProjTask = new New_Project_Task(taskId);
                editProjTask.ShowDialog();
            }
            else
            {
                NewTask editPersonalTask = new NewTask(taskId);
                editPersonalTask.ShowDialog();
            }

            LoadDashboardData();
        }

        private Label CreateCellLabel(string text)
        {
            return new Label
            {
                Text = text,
                Dock = DockStyle.Fill,
                Font = new Font("Segoe UI", 9.6F, FontStyle.Regular),
                TextAlign = ContentAlignment.MiddleLeft,
                Padding = new Padding(6, 0, 4, 0),
                Margin = new Padding(0)
            };
        }

        private void DeleteTask(int taskId, string title, bool isProjectTask, bool isAdminOrOwner)
        {
            if (isProjectTask && !isAdminOrOwner)
            {
                MessageBox.Show("Only the project Admin/Owner can delete project tasks.", "Access Denied", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (MessageBox.Show($"Delete task \"{title}\"?", "Confirm Delete", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes)
                return;

            try
            {
                using (SqlConnection conn = DbHelper.GetConnection())
                {
                    string query = "DELETE FROM Tasks WHERE TaskID = @TaskID";
                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@TaskID", taskId);
                        conn.Open();
                        cmd.ExecuteNonQuery();
                    }
                }
                LoadDashboardData();
            }
            catch (SqlException ex)
            {
                MessageBox.Show("Error deleting task: " + ex.Message, "Database Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void btnNewTask_Click(object sender, EventArgs e)
        {
            contextMenuStrip1.Show(btnNewTask, new Point(0, btnNewTask.Height));
        }

        private void newPersonalTaskToolStripMenuItem_Click(object sender, EventArgs e)
        {
            NewTask newTask = new NewTask();
            newTask.ShowDialog();
            LoadDashboardData();
        }

        private void newProjectTaskToolStripMenuItem_Click(object sender, EventArgs e)
        {
            New_Project_Task newTask = new New_Project_Task();
            newTask.ShowDialog();
            LoadDashboardData();
        }

        private void textBoxSearch_Enter(object sender, EventArgs e)
        {
            if (textBoxSearch.Text == "Search by title")
            {
                textBoxSearch.Text = "";
                textBoxSearch.ForeColor = Color.Black;
            }
        }

        private void textBoxSearch_Leave(object sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(textBoxSearch.Text))
            {
                textBoxSearch.Text = "Search by title";
                textBoxSearch.ForeColor = Color.Gray;
            }
        }

        private void Dashboard_Load(object sender, EventArgs e)
        {
            if (!this.TopLevel)
            {
                plnMainDashboard.Dock = DockStyle.Fill;
            }
            FixResponsiveLayout();
        }

        private void label3_Click(object sender, EventArgs e) { }
        private void label1_Click(object sender, EventArgs e) { }
        private void btnNavDashboard_Click(object sender, EventArgs e) { }
        private void lblUserName_Click(object sender, EventArgs e) { }
        private void label1_Click_1(object sender, EventArgs e) { }
        private void tableLayoutPanel1_Paint(object sender, PaintEventArgs e) { }
        private void label4_Click(object sender, EventArgs e) { }
        private void label5_Click(object sender, EventArgs e) { }
        private void lblNumDone_Click(object sender, EventArgs e) { }
        private void label6_Click(object sender, EventArgs e) { }
        private void label8_Click(object sender, EventArgs e) { }
        private void label4_Click_1(object sender, EventArgs e) { }
        private void label5_Click_1(object sender, EventArgs e) { }
        private void lblProject_Click(object sender, EventArgs e) { }
        private void tableLayoutPanel2_Paint(object sender, PaintEventArgs e) { }
        private void label4_Click_2(object sender, EventArgs e) { }
        private void btnEdit_Click(object sender, EventArgs e) { }
        private void label4_Click_3(object sender, EventArgs e) { }
        private void lblTitle_Click(object sender, EventArgs e) { }
        private void btnDelete_Click(object sender, EventArgs e) { }
        private void label17_Click(object sender, EventArgs e) { }
        private void btnSignOut_Click(object sender, EventArgs e) { }
        private void btnProjects_Click(object sender, EventArgs e) { }
        private void pnlSidebar_Paint(object sender, PaintEventArgs e) { }
        private void lblTotalTasks_Click(object sender, EventArgs e) { }
        private void label19_Click(object sender, EventArgs e) { }
        private void label22_Click(object sender, EventArgs e) { }
        private void plnMainDashboard_Paint(object sender, PaintEventArgs e) { }
        private void lblEmail_Click(object sender, EventArgs e) { }
        private void btnNotifications_Click(object sender, EventArgs e) { }
        private void btnReports_Click(object sender, EventArgs e) { }
        private void btnWorkFlowBoard_Click(object sender, EventArgs e) { }
        private void lblTaskify_Click(object sender, EventArgs e) { }
        private void tableLayoutPanel3_Paint(object sender, PaintEventArgs e) { }
        private void panel8_Paint(object sender, PaintEventArgs e) { }
        private void button3_Click(object sender, EventArgs e) { }
        private void button4_Click(object sender, EventArgs e) { }
        private void label23_Click(object sender, EventArgs e) { }
        private void label21_Click(object sender, EventArgs e) { }
        private void label20_Click(object sender, EventArgs e) { }
        private void label18_Click(object sender, EventArgs e) { }
        private void panel7_Paint(object sender, PaintEventArgs e) { }
        private void button1_Click(object sender, EventArgs e) { }
        private void button2_Click(object sender, EventArgs e) { }
        private void label16_Click(object sender, EventArgs e) { }
        private void label15_Click(object sender, EventArgs e) { }
        private void label14_Click(object sender, EventArgs e) { }
        private void label13_Click(object sender, EventArgs e) { }
        private void label12_Click(object sender, EventArgs e) { }
        private void label11_Click(object sender, EventArgs e) { }
        private void label9_Click(object sender, EventArgs e) { }
        private void label7_Click(object sender, EventArgs e) { }
        private void label5_Click_2(object sender, EventArgs e) { }
        private void pnlBTN_Paint(object sender, PaintEventArgs e) { }
        private void label4_Click_4(object sender, EventArgs e) { }
        private void label10_Click(object sender, EventArgs e) { }
        private void lblTableDeadline_Click(object sender, EventArgs e) { }
        private void lblTableAssignedTo_Click(object sender, EventArgs e) { }
        private void lblTableStatus_Click(object sender, EventArgs e) { }
        private void lblTablePriority_Click(object sender, EventArgs e) { }
        private void lblTableProject_Click(object sender, EventArgs e) { }
        private void lblTableAction_Click(object sender, EventArgs e) { }
        private void tableLayoutFilters_Paint(object sender, PaintEventArgs e) { }
        private void flowLayoutPanelDeadline_Paint(object sender, PaintEventArgs e) { }
        private void lblDeadline_Click(object sender, EventArgs e) { }
        private void cmbDeadline_SelectedIndexChanged(object sender, EventArgs e) { }
        private void flowLayoutPanelProject_Paint(object sender, PaintEventArgs e) { }
        private void cmbProject_SelectedIndexChanged(object sender, EventArgs e) { }
        private void flowLayoutPanelStatuse_Paint(object sender, PaintEventArgs e) { }
        private void cmbStatus_SelectedIndexChanged(object sender, EventArgs e) { }
        private void flowLayoutPanelPriorty_Paint(object sender, PaintEventArgs e) { }
        private void lblPriority_Click(object sender, EventArgs e) { }
        private void cmbPriority_SelectedIndexChanged(object sender, EventArgs e) { }
        private void flowLayoutPanelSearch_Paint(object sender, PaintEventArgs e) { }
        private void label2_Click(object sender, EventArgs e) { }
        private void textBoxSearch_TextChanged(object sender, EventArgs e) { }
        private void panel6_Paint(object sender, PaintEventArgs e) { }
        private void lblMessageNotif_Click(object sender, EventArgs e) { }
        private void panel1_Paint(object sender, PaintEventArgs e) { }
        private void label3_Click_1(object sender, EventArgs e) { }
        private void lblTotalTasks_Click_1(object sender, EventArgs e) { }
        private void panel5_Paint(object sender, PaintEventArgs e) { }
        private void pbCompletion_Click(object sender, EventArgs e) { }
        private void lblCompletion_Click(object sender, EventArgs e) { }
        private void panel4_Paint(object sender, PaintEventArgs e) { }
        private void lblOverDur_Click(object sender, EventArgs e) { }
        private void panel3_Paint(object sender, PaintEventArgs e) { }
        private void panel2_Paint(object sender, PaintEventArgs e) { }
        private void lblNumProgress_Click(object sender, EventArgs e) { }
        private void lblDate_Click(object sender, EventArgs e) { }
        private void label1_Click_2(object sender, EventArgs e) { }
        private void contextMenuStrip1_Opening(object sender, CancelEventArgs e) { }
        private void btnProfile_Click(object sender, EventArgs e) { }
    }
}