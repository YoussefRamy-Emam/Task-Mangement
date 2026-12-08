using Microsoft.Data.SqlClient;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Task_Mangement
{
    public partial class TeamMember : Form
    {
        private const string EmailPlaceholder = "friend@example.com";
        private readonly int projectId;
        private int activeProjectId;
        private int projectOwnerId;
        private string projectName = "Project";
        private bool hasRoleColumn = true;
        private bool canCurrentUserManage = false;
        private CancellationTokenSource _cts;

        private Button btnEditProject;
        private Panel pnlInviteContainer;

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

        private class TeamLoadPayload
        {
            public int ActiveProjectId { get; set; }
            public int ProjectOwnerId { get; set; }
            public string ProjectName { get; set; } = "Project";
            public bool HasRoleColumn { get; set; } = true;
            public List<TeamMemberRow> Members { get; set; } = new List<TeamMemberRow>();
        }

        public TeamMember() : this(0) { }

        public TeamMember(int projectId)
        {
            this.projectId = projectId;
            this.activeProjectId = projectId;
            InitializeComponent();
            SetupUI();
            _ = LoadTeamDataAsync();
        }

        private void SetupUI()
        {
            this.Text = "Team Members";
            this.StartPosition = FormStartPosition.CenterParent;
            this.WindowState = FormWindowState.Maximized;

            if (pnlMembersBorder.Parent is ScrollableControl scrollable)
                scrollable.AutoScroll = true;

            pnlInviteContainer = txtInviteEmail.Parent as Panel;

            btnCancel.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            btnCancel.Left = btnSave.Left - btnCancel.Width - 10;

            btnEditProject = new Button
            {
                Name = "btnEdit",
                Text = "Edit Project",
                Size = new Size(125, btnSave.Height),
                Top = btnSave.Top,
                Left = btnCancel.Left - 135,
                Anchor = AnchorStyles.Top | AnchorStyles.Right,
                BackColor = Color.White,
                ForeColor = Color.FromArgb(37, 99, 235),
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 9.5F, FontStyle.Bold),
                Cursor = Cursors.Hand
            };
            btnEditProject.FlatAppearance.BorderColor = Color.FromArgb(37, 99, 235);
            btnEditProject.Click += async (s, e) =>
            {
                if (activeProjectId == 0) return;
                using (New_Project editProjForm = new New_Project(activeProjectId))
                {
                    if (editProjForm.ShowDialog() == DialogResult.OK)
                    {
                        await LoadTeamDataAsync();
                    }
                }
            };

            btnSave.Parent.Controls.Add(btnEditProject);
            btnEditProject.BringToFront();

            if (cmbInviteRole.Items.Count > 0)
                cmbInviteRole.SelectedIndex = 0;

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

        private async Task LoadTeamDataAsync()
        {
            _cts?.Cancel();
            _cts?.Dispose();
            _cts = new CancellationTokenSource();
            CancellationToken token = _cts.Token;

            lblSubtitle.Text = "Loading team members...";
            btnSave.Enabled = false;
            btnSendInvite.Enabled = false;

            int requestedProjectId = projectId;

            try
            {
                TeamLoadPayload payload = await Task.Run(() =>
                {
                    token.ThrowIfCancellationRequested();
                    var result = new TeamLoadPayload
                    {
                        ActiveProjectId = requestedProjectId
                    };

                    using (SqlConnection conn = DbHelper.GetConnection())
                    {
                        conn.Open();

                        using (SqlCommand colCmd = new SqlCommand("SELECT COL_LENGTH('ProjectMembers', 'Role')", conn))
                        {
                            object colLen = colCmd.ExecuteScalar();
                            result.HasRoleColumn = colLen != null && colLen != DBNull.Value;
                        }

                        if (result.ActiveProjectId == 0)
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
                                if (res != null) result.ActiveProjectId = Convert.ToInt32(res);
                            }
                        }

                        if (result.ActiveProjectId == 0)
                            return result;

                        using (SqlCommand pCmd = new SqlCommand("SELECT ProjectName, OwnerID FROM Projects WHERE ProjectID = @PID", conn))
                        {
                            pCmd.Parameters.AddWithValue("@PID", result.ActiveProjectId);
                            using (SqlDataReader pr = pCmd.ExecuteReader())
                            {
                                if (pr.Read())
                                {
                                    result.ProjectName = pr["ProjectName"].ToString();
                                    result.ProjectOwnerId = Convert.ToInt32(pr["OwnerID"]);
                                }
                            }
                        }

                        string ownerSql = @"
                            SELECT U.UserID, U.FullName, U.Email, ISNULL(U.IsOnline, 0) AS IsOnline,
                                   (SELECT COUNT(*) FROM Tasks T WHERE T.ProjectID = @PID AND T.AssignedTo = U.UserID AND LOWER(T.Status) <> 'done') AS OpenTasks
                            FROM Users U
                            WHERE U.UserID = @OwnerID";

                        using (SqlCommand oCmd = new SqlCommand(ownerSql, conn))
                        {
                            oCmd.Parameters.AddWithValue("@PID", result.ActiveProjectId);
                            oCmd.Parameters.AddWithValue("@OwnerID", result.ProjectOwnerId);
                            using (SqlDataReader or = oCmd.ExecuteReader())
                            {
                                if (or.Read())
                                {
                                    result.Members.Add(new TeamMemberRow
                                    {
                                        UserID = Convert.ToInt32(or["UserID"]),
                                        FullName = or["FullName"].ToString(),
                                        Email = or["Email"].ToString(),
                                        Role = "Owner",
                                        OpenTasks = Convert.ToInt32(or["OpenTasks"]),
                                        IsOnline = Convert.ToBoolean(or["IsOnline"]),
                                        IsOwner = true
                                    });
                                }
                            }
                        }

                        string roleSelect = result.HasRoleColumn ? "ISNULL(PM.Role, 'Member') AS MemberRole," : "'Member' AS MemberRole,";
                        string membersSql = $@"
                            SELECT U.UserID, U.FullName, U.Email, {roleSelect} ISNULL(U.IsOnline, 0) AS IsOnline,
                                   (SELECT COUNT(*) FROM Tasks T WHERE T.ProjectID = @PID AND T.AssignedTo = U.UserID AND LOWER(T.Status) <> 'done') AS OpenTasks
                            FROM ProjectMembers PM
                            INNER JOIN Users U ON PM.UserID = U.UserID
                            WHERE PM.ProjectID = @PID AND U.UserID <> @OwnerID
                            ORDER BY U.FullName ASC";

                        using (SqlCommand mCmd = new SqlCommand(membersSql, conn))
                        {
                            mCmd.Parameters.AddWithValue("@PID", result.ActiveProjectId);
                            mCmd.Parameters.AddWithValue("@OwnerID", result.ProjectOwnerId);
                            using (SqlDataReader mr = mCmd.ExecuteReader())
                            {
                                while (mr.Read())
                                {
                                    result.Members.Add(new TeamMemberRow
                                    {
                                        UserID = Convert.ToInt32(mr["UserID"]),
                                        FullName = mr["FullName"].ToString(),
                                        Email = mr["Email"].ToString(),
                                        Role = mr["MemberRole"].ToString(),
                                        OpenTasks = Convert.ToInt32(mr["OpenTasks"]),
                                        IsOnline = Convert.ToBoolean(mr["IsOnline"]),
                                        IsOwner = false
                                    });
                                }
                            }
                        }
                    }

                    return result;
                }, token);

                if (token.IsCancellationRequested || this.IsDisposed) return;

                activeProjectId = payload.ActiveProjectId;
                projectOwnerId = payload.ProjectOwnerId;
                projectName = payload.ProjectName;
                hasRoleColumn = payload.HasRoleColumn;

                membersList.Clear();
                initialMemberIds.Clear();
                membersList.AddRange(payload.Members);
                foreach (var m in membersList)
                    initialMemberIds.Add(m.UserID);

                var currentUserEntry = membersList.FirstOrDefault(m => m.UserID == DbHelper.CurrentUserID);
                canCurrentUserManage = (projectOwnerId == DbHelper.CurrentUserID) ||
                                       (currentUserEntry != null && currentUserEntry.Role.Equals("Admin", StringComparison.OrdinalIgnoreCase));

                ApplyRolePermissions();
                RenderMembersTable();
            }
            catch (OperationCanceledException) { }
            catch (SqlException ex)
            {
                if (!this.IsDisposed)
                    MessageBox.Show("Error loading team members: " + ex.Message, "Database Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                if (!this.IsDisposed)
                {
                    btnSave.Enabled = true;
                    btnSendInvite.Enabled = true;
                }
            }
        }

        private void ApplyRolePermissions()
        {
            if (pnlInviteContainer != null)
            {
                pnlInviteContainer.Visible = canCurrentUserManage;
            }

            if (btnEditProject != null)
            {
                btnEditProject.Visible = canCurrentUserManage;
            }
            btnSave.Visible = canCurrentUserManage;
        }

        private void AdjustTableColumnsSpacing()
        {
            if (tblMembers.ColumnStyles.Count >= 5)
            {
                tblMembers.ColumnStyles[0] = new ColumnStyle(SizeType.Percent, 36F);
                tblMembers.ColumnStyles[1] = new ColumnStyle(SizeType.Percent, 17F);
                tblMembers.ColumnStyles[2] = new ColumnStyle(SizeType.Percent, 21F);
                tblMembers.ColumnStyles[3] = new ColumnStyle(SizeType.Percent, 15F);
                tblMembers.ColumnStyles[4] = new ColumnStyle(SizeType.Percent, 11F);
            }
        }

        private void RenderMembersTable()
        {
            lblSubtitle.Text = canCurrentUserManage
                ? $"{projectName} · {membersList.Count} {(membersList.Count == 1 ? "member" : "members")} (Click any member with open tasks to edit)"
                : $"{projectName} · {membersList.Count} {(membersList.Count == 1 ? "member" : "members")}";

            tblMembers.SuspendLayout();
            AdjustTableColumnsSpacing();

            tblMembers.Controls.Clear();
            tblMembers.RowStyles.Clear();

            int totalRows = membersList.Count + 1;
            tblMembers.RowCount = totalRows;

            tblMembers.RowStyles.Add(new RowStyle(SizeType.Absolute, 42F));
            for (int i = 0; i < membersList.Count; i++)
            {
                tblMembers.RowStyles.Add(new RowStyle(SizeType.Absolute, 66F));
            }

            lblColRole.Padding = new Padding(14, 0, 0, 0);
            lblColOpenTasks.Padding = new Padding(16, 0, 0, 0);
            lblColStatus.Padding = new Padding(16, 0, 0, 0);

            tblMembers.Controls.Add(lblColMember, 0, 0);
            tblMembers.Controls.Add(lblColRole, 1, 0);
            tblMembers.Controls.Add(lblColOpenTasks, 2, 0);
            tblMembers.Controls.Add(lblColStatus, 3, 0);
            tblMembers.Controls.Add(pnlColAction, 4, 0);

            for (int i = 0; i < membersList.Count; i++)
            {
                var m = membersList[i];
                int rowIndex = i + 1;
                bool canOpenMemberTasks = canCurrentUserManage && m.OpenTasks > 0;

                Panel pnlMember = new Panel
                {
                    BackColor = Color.White,
                    Dock = DockStyle.Fill,
                    Margin = new Padding(0, 0, 0, 1),
                    Cursor = canOpenMemberTasks ? Cursors.Hand : Cursors.Default
                };

                string initial = !string.IsNullOrWhiteSpace(m.FullName) ? m.FullName.Substring(0, 1).ToUpper() : "?";
                Panel pnlAvatar = new Panel
                {
                    BackColor = Color.FromArgb(37, 99, 235),
                    Location = new Point(20, 15),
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
                    Location = new Point(68, 14),
                    Text = m.FullName
                };

                Label lblEmail = new Label
                {
                    AutoSize = true,
                    Font = new Font("Segoe UI", 8.5F, FontStyle.Regular),
                    ForeColor = Color.FromArgb(107, 114, 128),
                    Location = new Point(68, 35),
                    Text = m.Email
                };

                pnlMember.Controls.Add(pnlAvatar);
                pnlMember.Controls.Add(lblName);
                pnlMember.Controls.Add(lblEmail);

                if (canOpenMemberTasks)
                {
                    EventHandler openMemberTasks = (s, e) => OpenMemberTasksEditor(m);
                    pnlMember.Click += openMemberTasks;
                    pnlAvatar.Click += openMemberTasks;
                    lblAvatar.Click += openMemberTasks;
                    lblName.Click += openMemberTasks;
                    lblEmail.Click += openMemberTasks;

                    pnlMember.MouseEnter += (s, e) => pnlMember.BackColor = Color.FromArgb(248, 250, 252);
                    pnlMember.MouseLeave += (s, e) => pnlMember.BackColor = Color.White;
                }

                Panel pnlRole = new Panel
                {
                    BackColor = Color.White,
                    Dock = DockStyle.Fill,
                    Margin = new Padding(0, 0, 0, 1)
                };

                if (m.IsOwner || !canCurrentUserManage)
                {
                    Panel pnlBadge = new Panel
                    {
                        BackColor = m.IsOwner ? Color.FromArgb(224, 231, 255) : Color.FromArgb(243, 244, 246),
                        Location = new Point(14, 20),
                        Size = new Size(92, 26)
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
                }
                else
                {
                    ComboBox cmbMemberRole = new ComboBox
                    {
                        DropDownStyle = ComboBoxStyle.DropDownList,
                        Font = new Font("Segoe UI", 8.8F, FontStyle.Bold),
                        ForeColor = Color.FromArgb(55, 65, 81),
                        Location = new Point(14, 19),
                        Size = new Size(105, 28)
                    };

                    if (cmbInviteRole.Items.Count > 0)
                    {
                        foreach (var item in cmbInviteRole.Items)
                            cmbMemberRole.Items.Add(item.ToString());
                    }
                    else
                    {
                        cmbMemberRole.Items.AddRange(new object[] { "Member", "Admin" });
                    }

                    int roleIdx = cmbMemberRole.FindStringExact(m.Role);
                    if (roleIdx < 0)
                    {
                        cmbMemberRole.Items.Add(m.Role);
                        roleIdx = cmbMemberRole.Items.Count - 1;
                    }
                    cmbMemberRole.SelectedIndex = roleIdx;

                    cmbMemberRole.SelectedIndexChanged += (s, e) =>
                    {
                        m.Role = cmbMemberRole.SelectedItem?.ToString() ?? "Member";
                    };

                    pnlRole.Controls.Add(cmbMemberRole);
                }

                Label lblTasks = new Label
                {
                    BackColor = Color.White,
                    Dock = DockStyle.Fill,
                    Font = new Font("Segoe UI", 9.8F, canOpenMemberTasks ? FontStyle.Bold : FontStyle.Regular),
                    ForeColor = canOpenMemberTasks ? Color.FromArgb(37, 99, 235) : Color.FromArgb(107, 114, 128),
                    Margin = new Padding(0, 0, 0, 1),
                    Padding = new Padding(16, 0, 0, 0),
                    Text = canOpenMemberTasks ? $"{m.OpenTasks}  (Manage)" : m.OpenTasks.ToString(),
                    TextAlign = ContentAlignment.MiddleLeft,
                    Cursor = canOpenMemberTasks ? Cursors.Hand : Cursors.Default
                };
                if (canOpenMemberTasks)
                {
                    lblTasks.Click += (s, e) => OpenMemberTasksEditor(m);
                }

                Panel pnlStatus = new Panel
                {
                    BackColor = Color.White,
                    Dock = DockStyle.Fill,
                    Margin = new Padding(0, 0, 0, 1)
                };
                Panel pnlDot = new Panel
                {
                    BackColor = m.IsOnline ? Color.FromArgb(16, 185, 129) : Color.FromArgb(156, 163, 175),
                    Location = new Point(16, 28),
                    Size = new Size(10, 10)
                };
                Label lblStatus = new Label
                {
                    AutoSize = true,
                    Font = new Font("Segoe UI", 9.5F, FontStyle.Regular),
                    ForeColor = Color.FromArgb(55, 65, 81),
                    Location = new Point(32, 23),
                    Text = m.IsOnline ? "Online" : "Offline"
                };
                pnlStatus.Controls.Add(pnlDot);
                pnlStatus.Controls.Add(lblStatus);

                Control actionCtrl;
                if (m.IsOwner || !canCurrentUserManage)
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
                        Padding = new Padding(14, 0, 0, 0),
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

            int tableHeight = 42 + (membersList.Count * 66) + 2;
            pnlMembersBorder.Height = Math.Max(108, tableHeight);

            if (pnlInviteContainer != null && pnlInviteContainer.Visible)
            {
                pnlInviteContainer.Top = pnlMembersBorder.Bottom + 18;
            }

            tblMembers.ResumeLayout();
        }

        private async void OpenMemberTasksEditor(TeamMemberRow member)
        {
            if (activeProjectId == 0 || !canCurrentUserManage || member.OpenTasks <= 0) return;

            var teamOptions = membersList
                .Select(x => new KeyValuePair<int, string>(x.UserID, x.FullName))
                .ToList();

            using (MemberTasksDialog dlg = new MemberTasksDialog(activeProjectId, projectName, member.UserID, member.FullName, teamOptions))
            {
                dlg.ShowDialog(this);
                await LoadTeamDataAsync();
            }
        }

        private async void btnSendInvite_Click(object sender, EventArgs e)
        {
            if (!canCurrentUserManage) return;

            errorProviderInvite.Clear();
            string inviteInput = txtInviteEmail.Text.Trim();

            if (string.IsNullOrWhiteSpace(inviteInput) || inviteInput == EmailPlaceholder)
            {
                errorProviderInvite.SetError(txtInviteEmail, "Please enter a valid email address or username.");
                txtInviteEmail.Focus();
                return;
            }

            string selectedRole = cmbInviteRole.SelectedItem?.ToString() ?? "Member";
            btnSendInvite.Enabled = false;
            string originalText = btnSendInvite.Text;
            btnSendInvite.Text = "Searching...";

            try
            {
                TeamMemberRow foundUser = await Task.Run(() =>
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
                                if (r.Read())
                                {
                                    return new TeamMemberRow
                                    {
                                        UserID = Convert.ToInt32(r["UserID"]),
                                        FullName = r["FullName"].ToString(),
                                        Email = r["Email"].ToString(),
                                        Role = selectedRole,
                                        OpenTasks = 0,
                                        IsOnline = Convert.ToBoolean(r["IsOnline"]),
                                        IsOwner = false
                                    };
                                }
                            }
                        }
                    }
                    return null;
                });

                if (foundUser == null)
                {
                    errorProviderInvite.SetError(txtInviteEmail, "No registered user found with this email.");
                    txtInviteEmail.Focus();
                    return;
                }

                if (membersList.Any(m => m.UserID == foundUser.UserID))
                {
                    errorProviderInvite.SetError(txtInviteEmail, "This user is already a member of this project.");
                    txtInviteEmail.Focus();
                    return;
                }

                membersList.Add(foundUser);
                txtInviteEmail.Clear();
                RenderMembersTable();
            }
            catch (SqlException ex)
            {
                MessageBox.Show("Database error: " + ex.Message, "Database Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                if (!this.IsDisposed)
                {
                    btnSendInvite.Text = originalText;
                    btnSendInvite.Enabled = true;
                }
            }
        }

        private async void btnSave_Click(object sender, EventArgs e)
        {
            if (activeProjectId == 0 || !canCurrentUserManage)
            {
                this.Close();
                return;
            }

            var nonOwners = membersList
                .Where(m => !m.IsOwner)
                .Select(m => new TeamMemberRow { UserID = m.UserID, Role = m.Role })
                .ToList();

            var currentNonOwnerIds = new HashSet<int>(nonOwners.Select(m => m.UserID));
            var addedIds = currentNonOwnerIds.Except(initialMemberIds).ToList();
            var removedIds = initialMemberIds.Except(currentNonOwnerIds).ToList();
            var existingIds = currentNonOwnerIds.Intersect(initialMemberIds).ToList();

            int targetProjectId = activeProjectId;
            string targetProjectName = projectName;
            bool includeRole = hasRoleColumn;

            btnSave.Enabled = false;
            string originalText = btnSave.Text;
            btnSave.Text = "Saving...";

            try
            {
                await Task.Run(() =>
                {
                    using (SqlConnection conn = DbHelper.GetConnection())
                    {
                        conn.Open();
                        using (SqlTransaction trans = conn.BeginTransaction())
                        {
                            try
                            {
                                foreach (int remId in removedIds)
                                {
                                    using (SqlCommand delCmd = new SqlCommand("DELETE FROM ProjectMembers WHERE ProjectID = @PID AND UserID = @UID", conn, trans))
                                    {
                                        delCmd.Parameters.AddWithValue("@PID", targetProjectId);
                                        delCmd.Parameters.AddWithValue("@UID", remId);
                                        delCmd.ExecuteNonQuery();
                                    }
                                }

                                if (includeRole)
                                {
                                    foreach (int exId in existingIds)
                                    {
                                        var memberObj = nonOwners.First(m => m.UserID == exId);
                                        using (SqlCommand roleCmd = new SqlCommand("UPDATE ProjectMembers SET Role = @Role WHERE ProjectID = @PID AND UserID = @UID", conn, trans))
                                        {
                                            roleCmd.Parameters.AddWithValue("@Role", memberObj.Role);
                                            roleCmd.Parameters.AddWithValue("@PID", targetProjectId);
                                            roleCmd.Parameters.AddWithValue("@UID", exId);
                                            roleCmd.ExecuteNonQuery();
                                        }
                                    }
                                }

                                string senderName = string.IsNullOrWhiteSpace(DbHelper.CurrentFullName) ? "Someone" : DbHelper.CurrentFullName;

                                foreach (int addId in addedIds)
                                {
                                    var memberObj = nonOwners.First(m => m.UserID == addId);
                                    string insSql = includeRole
                                        ? "INSERT INTO ProjectMembers (ProjectID, UserID, Role) VALUES (@PID, @UID, @Role)"
                                        : "INSERT INTO ProjectMembers (ProjectID, UserID) VALUES (@PID, @UID)";

                                    using (SqlCommand insCmd = new SqlCommand(insSql, conn, trans))
                                    {
                                        insCmd.Parameters.AddWithValue("@PID", targetProjectId);
                                        insCmd.Parameters.AddWithValue("@UID", addId);
                                        if (includeRole)
                                            insCmd.Parameters.AddWithValue("@Role", memberObj.Role);
                                        insCmd.ExecuteNonQuery();
                                    }

                                    using (SqlCommand notifCmd = new SqlCommand(@"
                                        INSERT INTO Notifications (UserID, Title, Details, Category, IsRead, CreatedAt)
                                        VALUES (@UID, @Title, @Details, 'Project', 0, GETDATE())", conn, trans))
                                    {
                                        notifCmd.Parameters.AddWithValue("@UID", addId);
                                        notifCmd.Parameters.AddWithValue("@Title", $"{senderName} added you to a project");
                                        notifCmd.Parameters.AddWithValue("@Details", $"You are now a {memberObj.Role} in \"{targetProjectName}\"");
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
                });

                MessageBox.Show("Team members updated successfully!", "Success", MessageBoxButtons.OK, MessageBoxIcon.Information);
                this.DialogResult = DialogResult.OK;
                this.Close();
            }
            catch (SqlException ex)
            {
                MessageBox.Show("Error saving team changes: " + ex.Message, "Database Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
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

        private void TeamMember_Load(object sender, EventArgs e) { }

        private class MemberTasksDialog : Form
        {
            private readonly int projId;
            private readonly string projName;
            private readonly int memberId;
            private readonly string memberName;
            private readonly List<KeyValuePair<int, string>> teamMembers;
            private CancellationTokenSource _dlgCts;

            private ListBox lstTasks;
            private TextBox txtTitle;
            private TextBox txtDescription;
            private ComboBox cmbStatus;
            private ComboBox cmbPriority;
            private ComboBox cmbAssignee;
            private DateTimePicker dtpDeadline;
            private Button btnUpdateTask;
            private Button btnDeleteTask;
            private Label lblCountInfo;

            private class TaskRecord
            {
                public int TaskID { get; set; }
                public string Title { get; set; }
                public string Description { get; set; }
                public string Status { get; set; }
                public string Priority { get; set; }
                public DateTime Deadline { get; set; }
                public int AssignedTo { get; set; }

                public override string ToString()
                {
                    return $"[{Status}]  {Title}  ({Deadline:MMM dd})";
                }
            }

            private readonly List<TaskRecord> tasks = new List<TaskRecord>();

            public MemberTasksDialog(int projId, string projName, int memberId, string memberName, List<KeyValuePair<int, string>> teamMembers)
            {
                this.projId = projId;
                this.projName = projName;
                this.memberId = memberId;
                this.memberName = memberName;
                this.teamMembers = teamMembers;

                BuildDialogUI();
                _ = LoadMemberTasksAsync();
            }

            private void BuildDialogUI()
            {
                this.Text = $"{memberName} - Tasks in {projName}";
                this.Size = new Size(860, 540);
                this.StartPosition = FormStartPosition.CenterParent;
                this.FormBorderStyle = FormBorderStyle.FixedDialog;
                this.MaximizeBox = false;
                this.MinimizeBox = false;
                this.BackColor = Color.FromArgb(248, 250, 252);

                Label lblHeader = new Label
                {
                    Text = $"Tasks assigned to {memberName}",
                    Font = new Font("Segoe UI", 14F, FontStyle.Bold),
                    ForeColor = Color.FromArgb(15, 23, 42),
                    Location = new Point(22, 16),
                    AutoSize = true
                };

                lblCountInfo = new Label
                {
                    Text = $"Project: {projName}",
                    Font = new Font("Segoe UI", 9.5F),
                    ForeColor = Color.FromArgb(100, 116, 139),
                    Location = new Point(24, 46),
                    AutoSize = true
                };

                lstTasks = new ListBox
                {
                    Location = new Point(22, 80),
                    Size = new Size(340, 395),
                    Font = new Font("Segoe UI", 10F),
                    BorderStyle = BorderStyle.FixedSingle,
                    BackColor = Color.White,
                    ItemHeight = 28
                };
                lstTasks.SelectedIndexChanged += (s, e) => PopulateEditorFromSelection();

                Panel pnlEditor = new Panel
                {
                    Location = new Point(380, 80),
                    Size = new Size(445, 395),
                    BackColor = Color.White,
                    BorderStyle = BorderStyle.FixedSingle
                };

                Label lblEditHeader = new Label
                {
                    Text = "Edit Selected Task",
                    Font = new Font("Segoe UI", 11.5F, FontStyle.Bold),
                    ForeColor = Color.FromArgb(30, 41, 59),
                    Location = new Point(18, 14),
                    AutoSize = true
                };

                Label lblT = new Label { Text = "Task Title", Font = new Font("Segoe UI", 9F, FontStyle.Bold), ForeColor = Color.FromArgb(71, 85, 105), Location = new Point(18, 48), AutoSize = true };
                txtTitle = new TextBox { Location = new Point(18, 68), Size = new Size(405, 28), Font = new Font("Segoe UI", 10F), BorderStyle = BorderStyle.FixedSingle };

                Label lblD = new Label { Text = "Description", Font = new Font("Segoe UI", 9F, FontStyle.Bold), ForeColor = Color.FromArgb(71, 85, 105), Location = new Point(18, 104), AutoSize = true };
                txtDescription = new TextBox { Location = new Point(18, 124), Size = new Size(405, 68), Font = new Font("Segoe UI", 9.5F), Multiline = true, ScrollBars = ScrollBars.Vertical, BorderStyle = BorderStyle.FixedSingle };

                Label lblS = new Label { Text = "Status", Font = new Font("Segoe UI", 9F, FontStyle.Bold), ForeColor = Color.FromArgb(71, 85, 105), Location = new Point(18, 204), AutoSize = true };
                cmbStatus = new ComboBox { Location = new Point(18, 224), Size = new Size(192, 28), Font = new Font("Segoe UI", 9.5F), DropDownStyle = ComboBoxStyle.DropDownList };
                cmbStatus.Items.AddRange(new object[] { "To Do", "In Progress", "Done" });

                Label lblP = new Label { Text = "Priority", Font = new Font("Segoe UI", 9F, FontStyle.Bold), ForeColor = Color.FromArgb(71, 85, 105), Location = new Point(231, 204), AutoSize = true };
                cmbPriority = new ComboBox { Location = new Point(231, 224), Size = new Size(192, 28), Font = new Font("Segoe UI", 9.5F), DropDownStyle = ComboBoxStyle.DropDownList };
                cmbPriority.Items.AddRange(new object[] { "Low", "Medium", "High", "Urgent" });

                Label lblA = new Label { Text = "Assigned To", Font = new Font("Segoe UI", 9F, FontStyle.Bold), ForeColor = Color.FromArgb(71, 85, 105), Location = new Point(18, 264), AutoSize = true };
                cmbAssignee = new ComboBox { Location = new Point(18, 284), Size = new Size(192, 28), Font = new Font("Segoe UI", 9.5F), DropDownStyle = ComboBoxStyle.DropDownList };
                foreach (var tm in teamMembers)
                    cmbAssignee.Items.Add(new ComboItem(tm.Key, tm.Value));

                Label lblDl = new Label { Text = "Deadline", Font = new Font("Segoe UI", 9F, FontStyle.Bold), ForeColor = Color.FromArgb(71, 85, 105), Location = new Point(231, 264), AutoSize = true };
                dtpDeadline = new DateTimePicker { Location = new Point(231, 284), Size = new Size(192, 28), Font = new Font("Segoe UI", 9.5F), Format = DateTimePickerFormat.Short };

                btnUpdateTask = new Button
                {
                    Text = "Save Task Changes",
                    Location = new Point(268, 338),
                    Size = new Size(155, 36),
                    BackColor = Color.FromArgb(37, 99, 235),
                    ForeColor = Color.White,
                    FlatStyle = FlatStyle.Flat,
                    Font = new Font("Segoe UI", 9.5F, FontStyle.Bold),
                    Cursor = Cursors.Hand
                };
                btnUpdateTask.FlatAppearance.BorderSize = 0;
                btnUpdateTask.Click += BtnUpdateTask_Click;

                btnDeleteTask = new Button
                {
                    Text = "Delete Task",
                    Location = new Point(18, 338),
                    Size = new Size(115, 36),
                    BackColor = Color.FromArgb(220, 38, 38),
                    ForeColor = Color.White,
                    FlatStyle = FlatStyle.Flat,
                    Font = new Font("Segoe UI", 9.5F, FontStyle.Bold),
                    Cursor = Cursors.Hand
                };
                btnDeleteTask.FlatAppearance.BorderSize = 0;
                btnDeleteTask.Click += BtnDeleteTask_Click;

                pnlEditor.Controls.AddRange(new Control[]
                {
                    lblEditHeader, lblT, txtTitle, lblD, txtDescription,
                    lblS, cmbStatus, lblP, cmbPriority, lblA, cmbAssignee,
                    lblDl, dtpDeadline, btnUpdateTask, btnDeleteTask
                });

                this.Controls.Add(lblHeader);
                this.Controls.Add(lblCountInfo);
                this.Controls.Add(lstTasks);
                this.Controls.Add(pnlEditor);
            }

            private async Task LoadMemberTasksAsync()
            {
                _dlgCts?.Cancel();
                _dlgCts?.Dispose();
                _dlgCts = new CancellationTokenSource();
                CancellationToken token = _dlgCts.Token;

                SetEditorEnabled(false);
                lblCountInfo.Text = $"Project: {projName} · Loading tasks...";

                try
                {
                    List<TaskRecord> fetchedTasks = await Task.Run(() =>
                    {
                        token.ThrowIfCancellationRequested();
                        var list = new List<TaskRecord>();

                        using (SqlConnection conn = DbHelper.GetConnection())
                        {
                            string sql = @"SELECT TaskID, Title, ISNULL(Description, '') AS Description,
                                                  ISNULL(Status, 'To Do') AS Status,
                                                  ISNULL(Priority, 'Medium') AS Priority,
                                                  Deadline, AssignedTo
                                           FROM Tasks
                                           WHERE ProjectID = @PID AND AssignedTo = @UID
                                           ORDER BY Deadline ASC";

                            using (SqlCommand cmd = new SqlCommand(sql, conn))
                            {
                                cmd.Parameters.AddWithValue("@PID", projId);
                                cmd.Parameters.AddWithValue("@UID", memberId);
                                conn.Open();

                                using (SqlDataReader r = cmd.ExecuteReader())
                                {
                                    while (r.Read())
                                    {
                                        list.Add(new TaskRecord
                                        {
                                            TaskID = Convert.ToInt32(r["TaskID"]),
                                            Title = r["Title"].ToString(),
                                            Description = r["Description"].ToString(),
                                            Status = r["Status"].ToString(),
                                            Priority = r["Priority"].ToString(),
                                            Deadline = r["Deadline"] != DBNull.Value ? Convert.ToDateTime(r["Deadline"]) : DateTime.Today,
                                            AssignedTo = Convert.ToInt32(r["AssignedTo"])
                                        });
                                    }
                                }
                            }
                        }

                        return list;
                    }, token);

                    if (token.IsCancellationRequested || this.IsDisposed) return;

                    tasks.Clear();
                    lstTasks.Items.Clear();
                    foreach (var t in fetchedTasks)
                    {
                        tasks.Add(t);
                        lstTasks.Items.Add(t);
                    }

                    lblCountInfo.Text = $"Project: {projName} · {tasks.Count} {(tasks.Count == 1 ? "task" : "tasks")} found";

                    if (lstTasks.Items.Count > 0)
                    {
                        lstTasks.SelectedIndex = 0;
                        SetEditorEnabled(true);
                    }
                    else
                    {
                        txtTitle.Clear();
                        txtDescription.Clear();
                        SetEditorEnabled(false);
                    }
                }
                catch (OperationCanceledException) { }
                catch (SqlException ex)
                {
                    if (!this.IsDisposed)
                        MessageBox.Show("Error loading member tasks: " + ex.Message, "Database Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }

            private void SetEditorEnabled(bool enabled)
            {
                txtTitle.Enabled = enabled;
                txtDescription.Enabled = enabled;
                cmbStatus.Enabled = enabled;
                cmbPriority.Enabled = enabled;
                cmbAssignee.Enabled = enabled;
                dtpDeadline.Enabled = enabled;
                btnUpdateTask.Enabled = enabled;
                btnDeleteTask.Enabled = enabled;
            }

            private void PopulateEditorFromSelection()
            {
                if (!(lstTasks.SelectedItem is TaskRecord selected)) return;

                txtTitle.Text = selected.Title;
                txtDescription.Text = selected.Description;
                dtpDeadline.Value = selected.Deadline;

                int sIdx = cmbStatus.FindStringExact(selected.Status);
                if (sIdx < 0)
                {
                    cmbStatus.Items.Add(selected.Status);
                    sIdx = cmbStatus.Items.Count - 1;
                }
                cmbStatus.SelectedIndex = sIdx;

                int pIdx = cmbPriority.FindStringExact(selected.Priority);
                if (pIdx < 0)
                {
                    cmbPriority.Items.Add(selected.Priority);
                    pIdx = cmbPriority.Items.Count - 1;
                }
                cmbPriority.SelectedIndex = pIdx;

                for (int i = 0; i < cmbAssignee.Items.Count; i++)
                {
                    if (cmbAssignee.Items[i] is ComboItem ci && ci.Id == selected.AssignedTo)
                    {
                        cmbAssignee.SelectedIndex = i;
                        break;
                    }
                }
            }

            private async void BtnUpdateTask_Click(object sender, EventArgs e)
            {
                if (!(lstTasks.SelectedItem is TaskRecord selected)) return;

                string newTitle = txtTitle.Text.Trim();
                if (string.IsNullOrWhiteSpace(newTitle))
                {
                    MessageBox.Show("Task title cannot be empty.", "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    txtTitle.Focus();
                    return;
                }

                string newDesc = txtDescription.Text.Trim();
                string newStatus = cmbStatus.SelectedItem?.ToString() ?? selected.Status;
                string newPriority = cmbPriority.SelectedItem?.ToString() ?? selected.Priority;
                DateTime newDeadline = dtpDeadline.Value.Date;
                int newAssigneeId = (cmbAssignee.SelectedItem is ComboItem ci) ? ci.Id : selected.AssignedTo;
                int taskId = selected.TaskID;
                int prevAssigneeId = selected.AssignedTo;

                btnUpdateTask.Enabled = false;
                btnDeleteTask.Enabled = false;
                string originalText = btnUpdateTask.Text;
                btnUpdateTask.Text = "Saving...";

                try
                {
                    await Task.Run(() =>
                    {
                        using (SqlConnection conn = DbHelper.GetConnection())
                        {
                            conn.Open();
                            string updateSql = @"UPDATE Tasks
                                                 SET Title = @Title,
                                                     Description = @Desc,
                                                     Status = @Status,
                                                     Priority = @Priority,
                                                     Deadline = @Deadline,
                                                     AssignedTo = @AssignedTo
                                                 WHERE TaskID = @TID";

                            using (SqlCommand cmd = new SqlCommand(updateSql, conn))
                            {
                                cmd.Parameters.AddWithValue("@Title", newTitle);
                                cmd.Parameters.AddWithValue("@Desc", string.IsNullOrEmpty(newDesc) ? (object)DBNull.Value : newDesc);
                                cmd.Parameters.AddWithValue("@Status", newStatus);
                                cmd.Parameters.AddWithValue("@Priority", newPriority);
                                cmd.Parameters.AddWithValue("@Deadline", newDeadline);
                                cmd.Parameters.AddWithValue("@AssignedTo", newAssigneeId);
                                cmd.Parameters.AddWithValue("@TID", taskId);
                                cmd.ExecuteNonQuery();
                            }

                            if (newAssigneeId != DbHelper.CurrentUserID)
                            {
                                string senderName = string.IsNullOrWhiteSpace(DbHelper.CurrentFullName) ? "Project Lead" : DbHelper.CurrentFullName;
                                string notifTitle = (newAssigneeId != prevAssigneeId)
                                    ? $"{senderName} assigned a task to you"
                                    : $"{senderName} updated your task";

                                using (SqlCommand nCmd = new SqlCommand(@"
                                    INSERT INTO Notifications (UserID, Title, Details, Category, IsRead, CreatedAt)
                                    VALUES (@UID, @Title, @Details, 'Task', 0, GETDATE())", conn))
                                {
                                    nCmd.Parameters.AddWithValue("@UID", newAssigneeId);
                                    nCmd.Parameters.AddWithValue("@Title", notifTitle);
                                    nCmd.Parameters.AddWithValue("@Details", $"\"{newTitle}\" in {projName} ({newStatus})");
                                    nCmd.ExecuteNonQuery();
                                }
                            }
                        }
                    });

                    MessageBox.Show("Task updated successfully!", "Saved", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    await LoadMemberTasksAsync();
                }
                catch (SqlException ex)
                {
                    MessageBox.Show("Error updating task: " + ex.Message, "Database Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
                finally
                {
                    if (!this.IsDisposed)
                    {
                        btnUpdateTask.Text = originalText;
                        btnUpdateTask.Enabled = true;
                        btnDeleteTask.Enabled = true;
                    }
                }
            }

            private async void BtnDeleteTask_Click(object sender, EventArgs e)
            {
                if (!(lstTasks.SelectedItem is TaskRecord selected)) return;

                if (MessageBox.Show($"Delete task \"{selected.Title}\"?", "Confirm Delete", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes)
                    return;

                int taskId = selected.TaskID;
                btnDeleteTask.Enabled = false;
                btnUpdateTask.Enabled = false;

                try
                {
                    await Task.Run(() =>
                    {
                        using (SqlConnection conn = DbHelper.GetConnection())
                        {
                            conn.Open();
                            using (SqlCommand cmd = new SqlCommand("DELETE FROM Tasks WHERE TaskID = @TID", conn))
                            {
                                cmd.Parameters.AddWithValue("@TID", taskId);
                                cmd.ExecuteNonQuery();
                            }
                        }
                    });

                    await LoadMemberTasksAsync();
                }
                catch (SqlException ex)
                {
                    MessageBox.Show("Error deleting task: " + ex.Message, "Database Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
                finally
                {
                    if (!this.IsDisposed)
                    {
                        btnDeleteTask.Enabled = true;
                        btnUpdateTask.Enabled = true;
                    }
                }
            }

            protected override void OnFormClosing(FormClosingEventArgs e)
            {
                _dlgCts?.Cancel();
                _dlgCts?.Dispose();
                base.OnFormClosing(e);
            }

            private class ComboItem
            {
                public int Id { get; }
                public string Name { get; }
                public ComboItem(int id, string name) { Id = id; Name = name; }
                public override string ToString() => Name;
            }
        }
    }
}