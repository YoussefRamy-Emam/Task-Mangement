using Microsoft.Data.SqlClient;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace Task_Mangement
{
    public partial class TeamMember : Form
    {
        private const string EmailPlaceholder = "friend@example.com";
        private readonly int projectId;
        private string projectName = "Project";

        private readonly List<TeamMemberRow> membersList = new List<TeamMemberRow>();
        private readonly HashSet<int> initialMemberIds = new HashSet<int>();

        private class TeamMemberRow
        {
            public int UserID { get; set; }
            public string FullName { get; set; }
            public string Email { get; set; }
            public string Role { get; set; }
            public int OpenTasks { get; set; }
            public bool IsOnline { get; set; }
            public bool IsOwner { get; set; }
        }

        public TeamMember() : this(0) { }

        public TeamMember(int projectId)
        {
            this.projectId = projectId;
            InitializeComponent();
            SetupUI();
            LoadTeamData();
        }

        private void SetupUI()
        {
            this.Text = "Team Members";
            this.StartPosition = FormStartPosition.CenterParent;
            this.WindowState = FormWindowState.Maximized;

            btnCancel.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            btnCancel.Left = btnSave.Left - btnCancel.Width - 10;

            cmbInviteRole.SelectedIndex = 0; // "Member" افتراضياً

            // تفعيل الـ Placeholder لخانة الإيميل
            txtInviteEmail.ForeColor = Color.FromArgb(156, 163, 175);
            txtInviteEmail.Enter += (s, e) =>
            {
                if (txtInviteEmail.Text == EmailPlaceholder)
                {
                    txtInviteEmail.Text = "";
                    txtInviteEmail.ForeColor = Color.FromArgb(17, 24, 39);
                }
            };
            txtInviteEmail.Leave += (s, e) =>
            {
                if (string.IsNullOrWhiteSpace(txtInviteEmail.Text))
                {
                    txtInviteEmail.Text = EmailPlaceholder;
                    txtInviteEmail.ForeColor = Color.FromArgb(156, 163, 175);
                }
            };

            txtInviteEmail.KeyDown += (s, e) =>
            {
                if (e.KeyCode == Keys.Enter)
                {
                    e.SuppressKeyPress = true;
                    btnSendInvite_Click(btnSendInvite, EventArgs.Empty);
                }
            };
        }

        private void LoadTeamData()
        {
            membersList.Clear();
            initialMemberIds.Clear();

            int targetProjectId = projectId;

            try
            {
                using (SqlConnection conn = DbHelper.GetConnection())
                {
                    conn.Open();

                    // لو اتفتح بدون ID صريح، هات أول مشروع يخص المستخدم
                    if (targetProjectId == 0)
                    {
                        string fallbackSql = @"SELECT TOP 1 P.ProjectID 
                                               FROM Projects P
                                               LEFT JOIN ProjectMembers PM ON P.ProjectID = PM.ProjectID
                                               WHERE P.OwnerID = @UID OR PM.UserID = @UID
                                               ORDER BY P.ProjectID DESC";
                        using (SqlCommand fbCmd = new SqlCommand(fallbackSql, conn))
                        {
                            fbCmd.Parameters.AddWithValue("@UID", DbHelper.CurrentUserID);
                            object res = fbCmd.ExecuteScalar();
                            if (res != null) targetProjectId = Convert.ToInt32(res);
                        }
                    }

                    if (targetProjectId == 0)
                    {
                        RenderMembersTable();
                        return;
                    }

                    // 1. جلب اسم المشروع وصاحبه
                    int ownerId = 0;
                    using (SqlCommand pCmd = new SqlCommand("SELECT ProjectName, OwnerID FROM Projects WHERE ProjectID = @PID", conn))
                    {
                        pCmd.Parameters.AddWithValue("@PID", targetProjectId);
                        using (SqlDataReader pr = pCmd.ExecuteReader())
                        {
                            if (pr.Read())
                            {
                                projectName = pr["ProjectName"].ToString();
                                ownerId = Convert.ToInt32(pr["OwnerID"]);
                            }
                        }
                    }

                    // 2. جلب بيانات الـ Owner وعدد مهامه المفتوحة في المشروع
                    string ownerSql = @"
                        SELECT U.UserID, U.FullName, U.Email, ISNULL(U.IsOnline, 0) AS IsOnline,
                               (SELECT COUNT(*) FROM Tasks T WHERE T.ProjectID = @PID AND T.AssignedTo = U.UserID AND LOWER(T.Status) <> 'done') AS OpenTasks
                        FROM Users U
                        WHERE U.UserID = @OwnerID";

                    using (SqlCommand oCmd = new SqlCommand(ownerSql, conn))
                    {
                        oCmd.Parameters.AddWithValue("@PID", targetProjectId);
                        oCmd.Parameters.AddWithValue("@OwnerID", ownerId);
                        using (SqlDataReader or = oCmd.ExecuteReader())
                        {
                            if (or.Read())
                            {
                                int uid = Convert.ToInt32(or["UserID"]);
                                membersList.Add(new TeamMemberRow
                                {
                                    UserID = uid,
                                    FullName = or["FullName"].ToString(),
                                    Email = or["Email"].ToString(),
                                    Role = "Owner",
                                    OpenTasks = Convert.ToInt32(or["OpenTasks"]),
                                    IsOnline = Convert.ToBoolean(or["IsOnline"]),
                                    IsOwner = true
                                });
                                initialMemberIds.Add(uid);
                            }
                        }
                    }

                    // 3. جلب باقي الأعضاء من ProjectMembers
                    string membersSql = @"
                        SELECT U.UserID, U.FullName, U.Email, ISNULL(U.IsOnline, 0) AS IsOnline,
                               (SELECT COUNT(*) FROM Tasks T WHERE T.ProjectID = @PID AND T.AssignedTo = U.UserID AND LOWER(T.Status) <> 'done') AS OpenTasks
                        FROM ProjectMembers PM
                        INNER JOIN Users U ON PM.UserID = U.UserID
                        WHERE PM.ProjectID = @PID AND U.UserID <> @OwnerID
                        ORDER BY U.FullName ASC";

                    using (SqlCommand mCmd = new SqlCommand(membersSql, conn))
                    {
                        mCmd.Parameters.AddWithValue("@PID", targetProjectId);
                        mCmd.Parameters.AddWithValue("@OwnerID", ownerId);
                        using (SqlDataReader mr = mCmd.ExecuteReader())
                        {
                            while (mr.Read())
                            {
                                int uid = Convert.ToInt32(mr["UserID"]);
                                membersList.Add(new TeamMemberRow
                                {
                                    UserID = uid,
                                    FullName = mr["FullName"].ToString(),
                                    Email = mr["Email"].ToString(),
                                    Role = "Member",
                                    OpenTasks = Convert.ToInt32(mr["OpenTasks"]),
                                    IsOnline = Convert.ToBoolean(mr["IsOnline"]),
                                    IsOwner = false
                                });
                                initialMemberIds.Add(uid);
                            }
                        }
                    }
                }
            }
            catch (SqlException ex)
            {
                MessageBox.Show("Error loading team members: " + ex.Message, "Database Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }

            RenderMembersTable();
        }

        private void RenderMembersTable()
        {
            lblSubtitle.Text = $"{projectName} · {membersList.Count} {(membersList.Count == 1 ? "member" : "members")}";

            tblMembers.SuspendLayout();
            tblMembers.Controls.Clear();
            tblMembers.RowStyles.Clear();

            int totalRows = membersList.Count + 1;
            tblMembers.RowCount = totalRows;

            // صف الهيدر (40px) + كل عضو (64px)
            tblMembers.RowStyles.Add(new RowStyle(SizeType.Absolute, 40F));
            for (int i = 0; i < membersList.Count; i++)
            {
                tblMembers.RowStyles.Add(new RowStyle(SizeType.Absolute, 64F));
            }

            // إعادة إضافة أعمدة الهيدر
            tblMembers.Controls.Add(lblColMember, 0, 0);
            tblMembers.Controls.Add(lblColRole, 1, 0);
            tblMembers.Controls.Add(lblColOpenTasks, 2, 0);
            tblMembers.Controls.Add(lblColStatus, 3, 0);
            tblMembers.Controls.Add(pnlColAction, 4, 0);

            for (int i = 0; i < membersList.Count; i++)
            {
                var m = membersList[i];
                int rowIndex = i + 1;

                // العمود 0: الأفاتار + الاسم + الإيميل
                Panel pnlMember = new Panel
                {
                    BackColor = Color.White,
                    Dock = DockStyle.Fill,
                    Margin = new Padding(0, 0, 0, 1)
                };

                string initial = !string.IsNullOrWhiteSpace(m.FullName) ? m.FullName.Substring(0, 1).ToUpper() : "?";
                Panel pnlAvatar = new Panel
                {
                    BackColor = Color.FromArgb(37, 99, 235),
                    Location = new Point(20, 14),
                    Size = new Size(36, 36)
                };
                Label lblAvatar = new Label
                {
                    Dock = DockStyle.Fill,
                    Font = new Font("Segoe UI", 11F, FontStyle.Bold),
                    ForeColor = Color.White,
                    Text = initial,
                    TextAlign = ContentAlignment.MiddleCenter
                };
                pnlAvatar.Controls.Add(lblAvatar);

                Label lblName = new Label
                {
                    AutoSize = true,
                    Font = new Font("Segoe UI", 10F, FontStyle.Bold),
                    ForeColor = Color.FromArgb(17, 24, 39),
                    Location = new Point(68, 13),
                    Text = m.FullName
                };

                Label lblEmail = new Label
                {
                    AutoSize = true,
                    Font = new Font("Segoe UI", 8.5F, FontStyle.Regular),
                    ForeColor = Color.FromArgb(107, 114, 128),
                    Location = new Point(68, 34),
                    Text = m.Email
                };

                pnlMember.Controls.Add(pnlAvatar);
                pnlMember.Controls.Add(lblName);
                pnlMember.Controls.Add(lblEmail);

                // العمود 1: البادج بتاع الـ Role
                Panel pnlRole = new Panel
                {
                    BackColor = Color.White,
                    Dock = DockStyle.Fill,
                    Margin = new Padding(0, 0, 0, 1)
                };
                Panel pnlBadge = new Panel
                {
                    BackColor = m.IsOwner ? Color.FromArgb(224, 231, 255) : Color.FromArgb(243, 244, 246),
                    Location = new Point(12, 19),
                    Size = new Size(76, 24)
                };
                Label lblBadge = new Label
                {
                    Dock = DockStyle.Fill,
                    Font = new Font("Segoe UI", 8.5F, FontStyle.Bold),
                    ForeColor = m.IsOwner ? Color.FromArgb(55, 48, 163) : Color.FromArgb(75, 85, 99),
                    Text = m.Role,
                    TextAlign = ContentAlignment.MiddleCenter
                };
                pnlBadge.Controls.Add(lblBadge);
                pnlRole.Controls.Add(pnlBadge);

                // العمود 2: Open tasks
                Label lblTasks = new Label
                {
                    BackColor = Color.White,
                    Dock = DockStyle.Fill,
                    Font = new Font("Segoe UI", 10F, FontStyle.Regular),
                    ForeColor = Color.FromArgb(17, 24, 39),
                    Margin = new Padding(0, 0, 0, 1),
                    Padding = new Padding(12, 0, 0, 0),
                    Text = m.OpenTasks.ToString(),
                    TextAlign = ContentAlignment.MiddleLeft
                };

                // العمود 3: Status (Online / Offline)
                Panel pnlStatus = new Panel
                {
                    BackColor = Color.White,
                    Dock = DockStyle.Fill,
                    Margin = new Padding(0, 0, 0, 1)
                };
                Panel pnlDot = new Panel
                {
                    BackColor = m.IsOnline ? Color.FromArgb(16, 185, 129) : Color.FromArgb(156, 163, 175),
                    Location = new Point(12, 26),
                    Size = new Size(10, 10)
                };
                Label lblStatus = new Label
                {
                    AutoSize = true,
                    Font = new Font("Segoe UI", 9.5F, FontStyle.Regular),
                    ForeColor = Color.FromArgb(55, 65, 81),
                    Location = new Point(28, 22),
                    Text = m.IsOnline ? "Online" : "Offline"
                };
                pnlStatus.Controls.Add(pnlDot);
                pnlStatus.Controls.Add(lblStatus);

                // العمود 4: زرار Remove للأعضاء غير الـ Owner
                Control actionCtrl;
                if (m.IsOwner)
                {
                    actionCtrl = new Panel
                    {
                        BackColor = Color.White,
                        Dock = DockStyle.Fill,
                        Margin = new Padding(0, 0, 0, 1)
                    };
                }
                else
                {
                    Label lblRemove = new Label
                    {
                        BackColor = Color.White,
                        Cursor = Cursors.Hand,
                        Dock = DockStyle.Fill,
                        Font = new Font("Segoe UI", 9.5F, FontStyle.Regular),
                        ForeColor = Color.FromArgb(220, 38, 38),
                        Margin = new Padding(0, 0, 0, 1),
                        Padding = new Padding(12, 0, 0, 0),
                        Text = "Remove",
                        TextAlign = ContentAlignment.MiddleLeft
                    };
                    lblRemove.Click += (s, e) =>
                    {
                        membersList.Remove(m);
                        RenderMembersTable();
                    };
                    actionCtrl = lblRemove;
                }

                tblMembers.Controls.Add(pnlMember, 0, rowIndex);
                tblMembers.Controls.Add(pnlRole, 1, rowIndex);
                tblMembers.Controls.Add(lblTasks, 2, rowIndex);
                tblMembers.Controls.Add(pnlStatus, 3, rowIndex);
                tblMembers.Controls.Add(actionCtrl, 4, rowIndex);
            }

            // ضبط ارتفاع الجدول تلقائياً حسب عدد الصفوف
            int tableHeight = 40 + (membersList.Count * 64) + 2;
            pnlMembersBorder.Height = Math.Max(106, tableHeight);

            tblMembers.ResumeLayout();
        }

        private void btnSendInvite_Click(object sender, EventArgs e)
        {
            errorProviderInvite.Clear();
            string inviteInput = txtInviteEmail.Text.Trim();

            if (string.IsNullOrWhiteSpace(inviteInput) || inviteInput == EmailPlaceholder)
            {
                errorProviderInvite.SetError(txtInviteEmail, "Please enter a valid email address or username.");
                txtInviteEmail.Focus();
                return;
            }

            try
            {
                using (SqlConnection conn = DbHelper.GetConnection())
                {
                    string query = @"SELECT TOP 1 UserID, FullName, Email, ISNULL(IsOnline, 0) AS IsOnline
                                     FROM Users
                                     WHERE LOWER(Email) = LOWER(@Input) OR LOWER(Username) = LOWER(@Input)";

                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@Input", inviteInput);
                        conn.Open();

                        using (SqlDataReader r = cmd.ExecuteReader())
                        {
                            if (!r.Read())
                            {
                                errorProviderInvite.SetError(txtInviteEmail, "No registered user found with this email.");
                                txtInviteEmail.Focus();
                                return;
                            }

                            int uid = Convert.ToInt32(r["UserID"]);
                            if (membersList.Any(m => m.UserID == uid))
                            {
                                errorProviderInvite.SetError(txtInviteEmail, "This user is already a member of this project.");
                                txtInviteEmail.Focus();
                                return;
                            }

                            string selectedRole = cmbInviteRole.SelectedItem?.ToString() ?? "Member";

                            membersList.Add(new TeamMemberRow
                            {
                                UserID = uid,
                                FullName = r["FullName"].ToString(),
                                Email = r["Email"].ToString(),
                                Role = selectedRole,
                                OpenTasks = 0,
                                IsOnline = Convert.ToBoolean(r["IsOnline"]),
                                IsOwner = false
                            });
                        }
                    }
                }

                txtInviteEmail.Clear();
                RenderMembersTable();
            }
            catch (SqlException ex)
            {
                MessageBox.Show("Database error: " + ex.Message, "Database Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void btnSave_Click(object sender, EventArgs e)
        {
            if (projectId == 0)
            {
                this.Close();
                return;
            }

            var currentNonOwnerIds = new HashSet<int>(membersList.Where(m => !m.IsOwner).Select(m => m.UserID));
            var addedIds = currentNonOwnerIds.Except(initialMemberIds).ToList();
            var removedIds = initialMemberIds.Except(currentNonOwnerIds).ToList();

            try
            {
                using (SqlConnection conn = DbHelper.GetConnection())
                {
                    conn.Open();
                    using (SqlTransaction trans = conn.BeginTransaction())
                    {
                        try
                        {
                            // 1. حذف الأعضاء اللي اتعملهم Remove
                            foreach (int remId in removedIds)
                            {
                                using (SqlCommand delCmd = new SqlCommand("DELETE FROM ProjectMembers WHERE ProjectID = @PID AND UserID = @UID", conn, trans))
                                {
                                    delCmd.Parameters.AddWithValue("@PID", projectId);
                                    delCmd.Parameters.AddWithValue("@UID", remId);
                                    delCmd.ExecuteNonQuery();
                                }
                            }

                            // 2. إضافة الأعضاء الجداد وإرسال إشعار لكل واحد
                            string senderName = string.IsNullOrWhiteSpace(DbHelper.CurrentFullName) ? "Someone" : DbHelper.CurrentFullName;

                            foreach (int addId in addedIds)
                            {
                                using (SqlCommand insCmd = new SqlCommand("INSERT INTO ProjectMembers (ProjectID, UserID) VALUES (@PID, @UID)", conn, trans))
                                {
                                    insCmd.Parameters.AddWithValue("@PID", projectId);
                                    insCmd.Parameters.AddWithValue("@UID", addId);
                                    insCmd.ExecuteNonQuery();
                                }

                                using (SqlCommand notifCmd = new SqlCommand(@"
                                    INSERT INTO Notifications (UserID, Title, Details, Category, IsRead, CreatedAt)
                                    VALUES (@UID, @Title, @Details, 'Project', 0, GETDATE())", conn, trans))
                                {
                                    notifCmd.Parameters.AddWithValue("@UID", addId);
                                    notifCmd.Parameters.AddWithValue("@Title", $"{senderName} added you to a project");
                                    notifCmd.Parameters.AddWithValue("@Details", $"You are now a member of \"{projectName}\"");
                                    notifCmd.ExecuteNonQuery();
                                }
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

                MessageBox.Show("Team members updated successfully!", "Success", MessageBoxButtons.OK, MessageBoxIcon.Information);
                this.DialogResult = DialogResult.OK;
                this.Close();
            }
            catch (SqlException ex)
            {
                MessageBox.Show("Error saving team changes: " + ex.Message, "Database Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void btnCancel_Click(object sender, EventArgs e)
        {
            this.DialogResult = DialogResult.Cancel;
            this.Close();
        }

        private void TeamMember_Load(object sender, EventArgs e) { }
    }
}