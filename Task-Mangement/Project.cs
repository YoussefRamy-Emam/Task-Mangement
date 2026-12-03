using Microsoft.Data.SqlClient;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Windows.Forms;

namespace Task_Mangement
{
    public partial class Project : Form
    {
        private FlowLayoutPanel flpProjectsList;
        private int selectedProjectId = 0;

        public Project()
        {
            InitializeComponent();
            lblDate.Text = DateTime.Now.ToString("dddd, MMM d yyyy");
            SetupDynamicProjectsLayout();
            plnProject.Resize += (s, e) => FixResponsiveLayout();
            LoadProjectsData();
        }

        // تجهيز حاوية المشاريع الديناميكية على الشمال وتنسيق بانيل الفريق على اليمين
        private void SetupDynamicProjectsLayout()
        {
            panel1.Visible = false; // إخفاء الكارت الثابت بتاع الـ Designer

            flpProjectsList = new FlowLayoutPanel
            {
                Location = new Point(21, 99),
                Size = new Size(575, 620),
                AutoScroll = true,
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false,
                BackColor = Color.Transparent
            };
            plnProject.Controls.Add(flpProjectsList);

            panel2.BorderStyle = BorderStyle.FixedSingle;
            FixResponsiveLayout();
        }

        private void FixResponsiveLayout()
        {
            int margin = 21;
            int gap = 20;
            int totalW = plnProject.ClientSize.Width;
            int totalH = plnProject.ClientSize.Height;
            if (totalW <= 600 || totalH <= 300) return;

            btnNewProject.Left = totalW - btnNewProject.Width - margin;

            int leftWidth = (int)((totalW - (margin * 2) - gap) * 0.54);
            int rightWidth = totalW - (margin * 2) - gap - leftWidth;

            flpProjectsList.Location = new Point(margin, 99);
            flpProjectsList.Size = new Size(leftWidth, totalH - 120);

            foreach (Control c in flpProjectsList.Controls)
            {
                if (c is Panel card)
                {
                    card.Width = leftWidth - 22;
                    LayoutCardInnerControls(card);
                }
            }

            panel2.Location = new Point(margin + leftWidth + gap, 99);
            panel2.Size = new Size(rightWidth, totalH - 120);
        }

        public void LoadProjectsData()
        {
            flpProjectsList.Controls.Clear();
            int firstProjectId = 0;
            bool selectedStillExists = false;

            try
            {
                using (SqlConnection conn = DbHelper.GetConnection())
                {
                    string query = @"
                        SELECT DISTINCT
                            P.ProjectID,
                            P.ProjectName,
                            ISNULL(P.Description, '') AS Description,
                            P.OwnerID,
                            U.Username AS OwnerUsername,
                            (SELECT COUNT(*) FROM Tasks T WHERE T.ProjectID = P.ProjectID) AS TotalTasks,
                            (SELECT COUNT(*) FROM Tasks T WHERE T.ProjectID = P.ProjectID AND LOWER(T.Status) = 'done') AS DoneTasks,
                            (SELECT COUNT(*) FROM (
                                SELECT OwnerID AS UID FROM Projects WHERE ProjectID = P.ProjectID
                                UNION
                                SELECT UserID AS UID FROM ProjectMembers WHERE ProjectID = P.ProjectID
                            ) M) AS MembersCount,
                            (SELECT MIN(T.Deadline) FROM Tasks T WHERE T.ProjectID = P.ProjectID AND LOWER(T.Status) <> 'done') AS NextDeadline
                        FROM Projects P
                        INNER JOIN Users U ON P.OwnerID = U.UserID
                        LEFT JOIN ProjectMembers PM ON P.ProjectID = PM.ProjectID
                        WHERE P.OwnerID = @UserID OR PM.UserID = @UserID
                        ORDER BY P.ProjectID DESC";

                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@UserID", DbHelper.CurrentUserID);
                        conn.Open();

                        using (SqlDataReader r = cmd.ExecuteReader())
                        {
                            while (r.Read())
                            {
                                int projId = Convert.ToInt32(r["ProjectID"]);
                                string name = r["ProjectName"].ToString();
                                string desc = r["Description"].ToString();
                                int ownerId = Convert.ToInt32(r["OwnerID"]);
                                string owner = r["OwnerUsername"].ToString();
                                int totalTasks = Convert.ToInt32(r["TotalTasks"]);
                                int doneTasks = Convert.ToInt32(r["DoneTasks"]);
                                int membersCount = Convert.ToInt32(r["MembersCount"]);
                                DateTime? nextDeadline = r["NextDeadline"] != DBNull.Value
                                    ? (DateTime?)Convert.ToDateTime(r["NextDeadline"])
                                    : null;

                                if (firstProjectId == 0) firstProjectId = projId;
                                if (projId == selectedProjectId) selectedStillExists = true;

                                Panel card = CreateProjectCard(projId, name, desc, ownerId, owner, totalTasks, doneTasks, membersCount, nextDeadline);
                                flpProjectsList.Controls.Add(card);
                            }
                        }
                    }
                }
            }
            catch (SqlException ex)
            {
                MessageBox.Show("Error loading projects: " + ex.Message, "Database Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }

            if (flpProjectsList.Controls.Count == 0)
            {
                selectedProjectId = 0;
                Label emptyLbl = new Label
                {
                    Text = "No projects yet. Click \"+ New Project\" to create one.",
                    Font = new Font("Segoe UI", 11F, FontStyle.Regular),
                    ForeColor = Color.FromArgb(100, 116, 139),
                    AutoSize = true,
                    Margin = new Padding(6, 20, 0, 0)
                };
                flpProjectsList.Controls.Add(emptyLbl);
                ClearTeamPanel();
            }
            else
            {
                int targetId = selectedStillExists ? selectedProjectId : firstProjectId;
                SelectProject(targetId);
            }
        }

        private Panel CreateProjectCard(int projId, string name, string desc, int ownerId, string owner, int totalTasks, int doneTasks, int membersCount, DateTime? nextDeadline)
        {
            int percent = totalTasks > 0 ? (int)Math.Round((double)doneTasks / totalTasks * 100) : 0;
            int cardWidth = Math.Max(480, flpProjectsList.Width - 22);
            bool isOwner = (ownerId == DbHelper.CurrentUserID);

            Panel card = new Panel
            {
                Name = "projCard_" + projId,
                Tag = projId,
                BackColor = Color.White,
                BorderStyle = BorderStyle.FixedSingle,
                Size = new Size(cardWidth, 205),
                Margin = new Padding(0, 0, 0, 14),
                Cursor = Cursors.Hand
            };

            Label lblName = new Label
            {
                Name = "lblName",
                Text = name,
                Font = new Font("Segoe UI", 18F, FontStyle.Bold),
                ForeColor = Color.FromArgb(27, 37, 64),
                Location = new Point(14, 12),
                AutoSize = true
            };

            Label lblOwner = new Label
            {
                Name = "lblOwner",
                Text = "Owner: " + owner,
                Font = new Font("Segoe UI Semibold", 9.5F, FontStyle.Bold),
                ForeColor = Color.FromArgb(71, 85, 105),
                BackColor = Color.FromArgb(241, 245, 249),
                Padding = new Padding(8, 3, 8, 3),
                AutoSize = true,
                Top = 18
            };

            Label lblDesc = new Label
            {
                Name = "lblDesc",
                Text = string.IsNullOrWhiteSpace(desc) ? "No description provided." : desc,
                Font = new Font("Segoe UI", 9.8F, FontStyle.Regular),
                ForeColor = Color.FromArgb(100, 116, 139),
                Location = new Point(16, 55),
                Size = new Size(cardWidth - 32, 26),
                AutoEllipsis = true
            };

            ProgressBar pb = new ProgressBar
            {
                Name = "pbProj",
                Location = new Point(16, 98),
                Size = new Size(cardWidth - 95, 16),
                Value = Math.Min(100, Math.Max(0, percent))
            };

            Label lblPct = new Label
            {
                Name = "lblPct",
                Text = percent + "%",
                Font = new Font("Segoe UI Semibold", 13F, FontStyle.Bold),
                ForeColor = Color.FromArgb(15, 23, 42),
                AutoSize = true,
                Top = 92
            };

            string deadlineStr = nextDeadline.HasValue ? nextDeadline.Value.ToString("MMM dd") : "None";
            Label lblMeta = new Label
            {
                Name = "lblMeta",
                Text = $"{totalTasks} task · {membersCount} member · Next deadline: {deadlineStr}",
                Font = new Font("Segoe UI Semibold", 9.2F, FontStyle.Bold),
                ForeColor = Color.FromArgb(71, 85, 105),
                Location = new Point(16, 147),
                AutoSize = true
            };

            Button btnCardEdit = new Button
            {
                Name = "btnCardEdit",
                Text = "Edit",
                Size = new Size(68, 36),
                Top = 138,
                BackColor = Color.FromArgb(47, 111, 237),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 9.5F, FontStyle.Bold),
                Cursor = Cursors.Hand
            };
            btnCardEdit.FlatAppearance.BorderSize = 0;
            btnCardEdit.Click += (s, e) =>
            {
                SelectProject(projId);
                TeamMember teamMemberForm = new TeamMember(projId);
                teamMemberForm.ShowDialog();
                LoadProjectsData();
            };

            Button btnCardReport = new Button
            {
                Name = "btnCardReport",
                Text = "Report",
                Size = new Size(76, 36),
                Top = 138,
                BackColor = Color.FromArgb(47, 111, 237),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 9.5F, FontStyle.Bold),
                Cursor = Cursors.Hand
            };
            btnCardReport.FlatAppearance.BorderSize = 0;
            btnCardReport.Click += (s, e) =>
            {
                SelectProject(projId);
                ReportProjectTeam reportProjectForm = new ReportProjectTeam(projId);
                reportProjectForm.ShowDialog();
            };

            Button btnCardDelete = new Button
            {
                Name = "btnCardDelete",
                Text = "Delete",
                Size = new Size(74, 36),
                Top = 138,
                BackColor = Color.FromArgb(220, 38, 38),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 9.5F, FontStyle.Bold),
                Cursor = Cursors.Hand,
                Visible = isOwner
            };
            btnCardDelete.FlatAppearance.BorderSize = 0;
            btnCardDelete.Click += (s, e) => DeleteProjectWithAllTasks(projId, name);

            card.Controls.Add(lblName);
            card.Controls.Add(lblOwner);
            card.Controls.Add(lblDesc);
            card.Controls.Add(pb);
            card.Controls.Add(lblPct);
            card.Controls.Add(lblMeta);
            card.Controls.Add(btnCardEdit);
            card.Controls.Add(btnCardReport);
            card.Controls.Add(btnCardDelete);

            EventHandler selectHandler = (s, e) => SelectProject(projId);
            card.Click += selectHandler;
            lblName.Click += selectHandler;
            lblDesc.Click += selectHandler;
            lblMeta.Click += selectHandler;
            lblOwner.Click += selectHandler;

            LayoutCardInnerControls(card);
            return card;
        }

        private void LayoutCardInnerControls(Panel card)
        {
            int w = card.Width;
            Control owner = card.Controls["lblOwner"];
            Control desc = card.Controls["lblDesc"];
            Control pb = card.Controls["pbProj"];
            Control pct = card.Controls["lblPct"];
            Control btnEditCtrl = card.Controls["btnCardEdit"];
            Control btnRepCtrl = card.Controls["btnCardReport"];
            Control btnDelCtrl = card.Controls["btnCardDelete"];

            if (owner != null) owner.Left = w - owner.Width - 16;
            if (desc != null) desc.Width = w - 32;
            if (pb != null) pb.Width = w - 95;
            if (pct != null) pct.Left = w - pct.Width - 16;

            int rightEdge = w - 16;
            if (btnDelCtrl != null && btnDelCtrl.Visible)
            {
                btnDelCtrl.Left = rightEdge - btnDelCtrl.Width;
                rightEdge = btnDelCtrl.Left - 6;
            }
            if (btnRepCtrl != null)
            {
                btnRepCtrl.Left = rightEdge - btnRepCtrl.Width;
                rightEdge = btnRepCtrl.Left - 6;
            }
            if (btnEditCtrl != null)
            {
                btnEditCtrl.Left = rightEdge - btnEditCtrl.Width;
            }
        }

        // حذف المشروع وكل المهام المرتبطة به من عند جميع الأعضاء
        private void DeleteProjectWithAllTasks(int projId, string projName)
        {
            DialogResult confirm = MessageBox.Show(
                $"Are you sure you want to delete project \"{projName}\"?\n\nThis will permanently delete ALL tasks assigned to all team members in this project.",
                "Confirm Project Delete",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Warning);

            if (confirm != DialogResult.Yes) return;

            try
            {
                using (SqlConnection conn = DbHelper.GetConnection())
                {
                    conn.Open();
                    using (SqlTransaction trans = conn.BeginTransaction())
                    {
                        try
                        {
                            // 1. حذف كل المهام المرتبطة بهذا المشروع من عند جميع المستخدمين
                            using (SqlCommand delTasksCmd = new SqlCommand("DELETE FROM Tasks WHERE ProjectID = @PID", conn, trans))
                            {
                                delTasksCmd.Parameters.AddWithValue("@PID", projId);
                                delTasksCmd.ExecuteNonQuery();
                            }

                            // 2. حذف كل الأعضاء المرتبطين بهذا المشروع
                            using (SqlCommand delMembersCmd = new SqlCommand("DELETE FROM ProjectMembers WHERE ProjectID = @PID", conn, trans))
                            {
                                delMembersCmd.Parameters.AddWithValue("@PID", projId);
                                delMembersCmd.ExecuteNonQuery();
                            }

                            // 3. حذف المشروع نفسه
                            using (SqlCommand delProjCmd = new SqlCommand("DELETE FROM Projects WHERE ProjectID = @PID", conn, trans))
                            {
                                delProjCmd.Parameters.AddWithValue("@PID", projId);
                                delProjCmd.ExecuteNonQuery();
                            }

                            trans.Commit();
                        }
                        catch
                        {
                            trans.Rollback();
                            throw;
                        }
                    }
                }

                if (selectedProjectId == projId)
                    selectedProjectId = 0;

                MessageBox.Show($"Project \"{projName}\" and all its tasks have been deleted.", "Project Deleted", MessageBoxButtons.OK, MessageBoxIcon.Information);
                LoadProjectsData();
            }
            catch (SqlException ex)
            {
                MessageBox.Show("Error deleting project: " + ex.Message, "Database Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void SelectProject(int projId)
        {
            selectedProjectId = projId;

            foreach (Control c in flpProjectsList.Controls)
            {
                if (c is Panel card && card.Tag is int id)
                {
                    card.BackColor = (id == projId) ? Color.FromArgb(248, 250, 252) : Color.White;
                }
            }

            LoadProjectTeam(projId);
        }

        private void ClearTeamPanel()
        {
            panel2.Controls.Clear();
            Label lblEmpty = new Label
            {
                Text = "Select a project to view its team",
                Font = new Font("Segoe UI", 12F, FontStyle.Bold),
                ForeColor = Color.FromArgb(100, 116, 139),
                Location = new Point(16, 20),
                AutoSize = true
            };
            panel2.Controls.Add(lblEmpty);
        }

        private void LoadProjectTeam(int projId)
        {
            panel2.SuspendLayout();
            panel2.Controls.Clear();

            string projectName = "Project";
            var members = new List<(string FullName, string Email, bool IsOnline)>();

            try
            {
                using (SqlConnection conn = DbHelper.GetConnection())
                {
                    conn.Open();

                    using (SqlCommand pCmd = new SqlCommand("SELECT ProjectName FROM Projects WHERE ProjectID = @PID", conn))
                    {
                        pCmd.Parameters.AddWithValue("@PID", projId);
                        object res = pCmd.ExecuteScalar();
                        if (res != null) projectName = res.ToString();
                    }

                    string membersQuery = @"
                        SELECT DISTINCT U.UserID, U.FullName, U.Email, ISNULL(U.IsOnline, 0) AS IsOnline
                        FROM Users U
                        WHERE U.UserID IN (
                            SELECT OwnerID FROM Projects WHERE ProjectID = @PID
                            UNION
                            SELECT UserID FROM ProjectMembers WHERE ProjectID = @PID
                        )
                        ORDER BY U.FullName ASC";

                    using (SqlCommand mCmd = new SqlCommand(membersQuery, conn))
                    {
                        mCmd.Parameters.AddWithValue("@PID", projId);
                        using (SqlDataReader r = mCmd.ExecuteReader())
                        {
                            while (r.Read())
                            {
                                members.Add((
                                    r["FullName"].ToString(),
                                    r["Email"].ToString(),
                                    Convert.ToBoolean(r["IsOnline"])
                                ));
                            }
                        }
                    }
                }
            }
            catch (SqlException ex)
            {
                MessageBox.Show("Error loading team: " + ex.Message, "Database Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }

            Label lblHeader = new Label
            {
                Text = $"Team {projectName} Project",
                Font = new Font("Segoe UI", 18F, FontStyle.Bold),
                ForeColor = Color.FromArgb(27, 37, 64),
                Location = new Point(16, 16),
                AutoSize = true
            };

            Label lblSub = new Label
            {
                Text = "Members see the project as soon as you add them",
                Font = new Font("Segoe UI", 9.8F, FontStyle.Regular),
                ForeColor = Color.FromArgb(100, 116, 139),
                Location = new Point(18, 54),
                AutoSize = true
            };

            panel2.Controls.Add(lblHeader);
            panel2.Controls.Add(lblSub);

            int y = 96;
            foreach (var m in members)
            {
                Panel rowPanel = new Panel
                {
                    Location = new Point(16, y),
                    Size = new Size(panel2.ClientSize.Width - 36, 54),
                    Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
                };

                string initial = !string.IsNullOrWhiteSpace(m.FullName) ? m.FullName.Substring(0, 1).ToUpper() : "?";
                Label avatar = new Label
                {
                    Text = initial,
                    Size = new Size(44, 44),
                    Location = new Point(0, 5),
                    BackColor = Color.FromArgb(226, 232, 240),
                    ForeColor = Color.FromArgb(30, 41, 59),
                    Font = new Font("Segoe UI", 13F, FontStyle.Bold),
                    TextAlign = ContentAlignment.MiddleCenter
                };

                Label lblMName = new Label
                {
                    Text = m.FullName,
                    Font = new Font("Segoe UI Semibold", 10.5F, FontStyle.Bold),
                    ForeColor = Color.FromArgb(15, 23, 42),
                    Location = new Point(56, 5),
                    AutoSize = true
                };

                Label lblMEmail = new Label
                {
                    Text = m.Email,
                    Font = new Font("Segoe UI", 8.5F, FontStyle.Regular),
                    ForeColor = Color.FromArgb(100, 116, 139),
                    Location = new Point(56, 28),
                    AutoSize = true
                };

                Label lblStatus = new Label
                {
                    Text = m.IsOnline ? "● Online" : "● Offline",
                    Font = new Font("Segoe UI Semibold", 9.2F, FontStyle.Bold),
                    ForeColor = m.IsOnline ? Color.LimeGreen : Color.FromArgb(148, 163, 184),
                    AutoSize = true,
                    Top = 16,
                    Anchor = AnchorStyles.Top | AnchorStyles.Right
                };
                lblStatus.Left = rowPanel.Width - lblStatus.Width - 6;

                rowPanel.Controls.Add(avatar);
                rowPanel.Controls.Add(lblMName);
                rowPanel.Controls.Add(lblMEmail);
                rowPanel.Controls.Add(lblStatus);

                panel2.Controls.Add(rowPanel);
                y += 60;
            }

            panel2.ResumeLayout();
        }

        private void btnNewProject_Click(object sender, EventArgs e)
        {
            New_Project newProjectForm = new New_Project();
            newProjectForm.ShowDialog();
            LoadProjectsData();
        }

        private void btnEdit_Click(object sender, EventArgs e)
        {
            if (selectedProjectId == 0) return;
            TeamMember teamMemberForm = new TeamMember(selectedProjectId);
            teamMemberForm.ShowDialog();
            LoadProjectsData();
        }

        private void button1_Click(object sender, EventArgs e)
        {
            ReportProjectTeam reportProjectForm = new ReportProjectTeam();
            reportProjectForm.ShowDialog();
        }

        private void btnReportProject_Click(object sender, EventArgs e)
        {
            if (selectedProjectId == 0) return;
            ReportProjectTeam reportProjectForm = new ReportProjectTeam(selectedProjectId);
            reportProjectForm.ShowDialog();
        }

        private void Project_Load(object sender, EventArgs e)
        {
            if (!this.TopLevel)
            {
                plnProject.Dock = DockStyle.Fill;
            }
            FixResponsiveLayout();
        }

        private void label1_Click(object sender, EventArgs e) { }
        private void label1_Click_1(object sender, EventArgs e) { }
        private void pbCompletion_Click(object sender, EventArgs e) { }
        private void label10_Click(object sender, EventArgs e) { }
        private void label11_Click(object sender, EventArgs e) { }
        private void label15_Click(object sender, EventArgs e) { }
        private void label9_Click(object sender, EventArgs e) { }
        private void lblDote1_Click(object sender, EventArgs e) { }
        private void label24_Click(object sender, EventArgs e) { }
        private void label30_Click(object sender, EventArgs e) { }
        private void plnProject_Paint(object sender, PaintEventArgs e) { }
        private void btnNavDashboard_Click(object sender, EventArgs e) { }
        private void newProjectTaskToolStripMenuItem_Click(object sender, EventArgs e) { }
        private void contextMenuStrip1_Opening(object sender, CancelEventArgs e) { }
        private void newPersonalTaskToolStripMenuItem_Click(object sender, EventArgs e) { }
        private void panel2_Paint(object sender, PaintEventArgs e) { }
        private void textBoxSearch_TextChanged(object sender, EventArgs e) { }
        private void btnAdd_Click(object sender, EventArgs e) { }
        private void label31_Click(object sender, EventArgs e) { }
        private void label30_Click_1(object sender, EventArgs e) { }
        private void label28_Click(object sender, EventArgs e) { }
        private void label29_Click(object sender, EventArgs e) { }
        private void label26_Click(object sender, EventArgs e) { }
        private void label27_Click(object sender, EventArgs e) { }
        private void label24_Click_1(object sender, EventArgs e) { }
        private void label25_Click(object sender, EventArgs e) { }
        private void label12_Click(object sender, EventArgs e) { }
        private void label23_Click(object sender, EventArgs e) { }
        private void label21_Click(object sender, EventArgs e) { }
        private void label22_Click(object sender, EventArgs e) { }
        private void flowLayoutPanel5_Paint(object sender, PaintEventArgs e) { }
        private void flowLayoutPanel4_Paint(object sender, PaintEventArgs e) { }
        private void label19_Click(object sender, EventArgs e) { }
        private void label20_Click(object sender, EventArgs e) { }
        private void label17_Click(object sender, EventArgs e) { }
        private void label18_Click(object sender, EventArgs e) { }
        private void flowLayoutPanel3_Paint(object sender, PaintEventArgs e) { }
        private void label13_Click(object sender, EventArgs e) { }
        private void label14_Click(object sender, EventArgs e) { }
        private void flowLayoutPanel2_Paint(object sender, PaintEventArgs e) { }
        private void label15_Click_1(object sender, EventArgs e) { }
        private void flowLayoutPanel1_Paint(object sender, PaintEventArgs e) { }
        private void label16_Click(object sender, EventArgs e) { }
        private void label11_Click_1(object sender, EventArgs e) { }
        private void label10_Click_1(object sender, EventArgs e) { }
        private void label9_Click_1(object sender, EventArgs e) { }
        private void label8_Click(object sender, EventArgs e) { }
        private void lblDate_Click(object sender, EventArgs e) { }
        private void panel1_Paint(object sender, PaintEventArgs e) { }
        private void label3_Click(object sender, EventArgs e) { }
        private void label2_Click(object sender, EventArgs e) { }
        private void label1_Click_2(object sender, EventArgs e) { }
        private void progressBar1_Click(object sender, EventArgs e) { }
        private void label7_Click(object sender, EventArgs e) { }
        private void label6_Click(object sender, EventArgs e) { }
        private void label5_Click(object sender, EventArgs e) { }
        private void label4_Click(object sender, EventArgs e) { }
        private void lblTitleProjects_Click(object sender, EventArgs e) { }
        private void lblEmail_Click(object sender, EventArgs e) { }
        private void lblUserName_Click(object sender, EventArgs e) { }
        private void btnSignOut_Click(object sender, EventArgs e)
        {
            this.DialogResult = DialogResult.Yes;
            this.Close();
        }
        private void lblNumNotif_Click(object sender, EventArgs e) { }
        private void btnNotifications_Click(object sender, EventArgs e) { }
        private void btnReports_Click(object sender, EventArgs e) { }
        private void btnWorkFlowBoard_Click(object sender, EventArgs e) { }
        private void btnProjects_Click(object sender, EventArgs e) { }
        private void lblTaskify_Click(object sender, EventArgs e) { }
        private void pnlSBProject_Paint(object sender, PaintEventArgs e) { }
        private void btnProfile_Click(object sender, EventArgs e) { }
    }
}