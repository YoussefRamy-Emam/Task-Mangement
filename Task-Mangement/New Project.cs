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
    public partial class New_Project : Form
    {
        private const string NamePlaceholder = "CS312 Project";
        private const string DescPlaceholder = "Windows Form app ,TCP, Database";
        private const string AddMemberPlaceholder = "Add member by user name or email";

        private readonly int? editProjectId = null;
        private FlowLayoutPanel flpMembers;
        private readonly List<MemberItem> teamMembers = new List<MemberItem>();
        private readonly HashSet<int> initialMemberIds = new HashSet<int>();
        private CancellationTokenSource _cts;

        private class MemberItem
        {
            public int UserID { get; set; }
            public string FullName { get; set; }
            public string Email { get; set; }
            public string Role { get; set; } = "Member";
            public bool IsOwner { get; set; }
        }

        private class EditProjectPayload
        {
            public string ProjectName { get; set; }
            public string Description { get; set; }
            public DateTime? Deadline { get; set; }
            public List<MemberItem> Members { get; set; } = new List<MemberItem>();
            public List<int> InitialIds { get; set; } = new List<int>();
        }

        public New_Project()
        {
            InitializeComponent();
            SetupFormDefaults();
            SetupDynamicMembersPanel();
        }

        public New_Project(int projectId)
        {
            this.editProjectId = projectId;
            InitializeComponent();
            SetupFormDefaults();
            SetupDynamicMembersPanel();
            _ = LoadProjectForEditAsync(projectId);
        }

        private void SetupFormDefaults()
        {
            this.StartPosition = FormStartPosition.CenterParent;
            this.FormBorderStyle = FormBorderStyle.FixedDialog;
            this.MaximizeBox = false;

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

            txtadd.ForeColor = Color.Gray;
            txtadd.Enter += (s, e) =>
            {
                if (txtadd.Text == AddMemberPlaceholder)
                {
                    txtadd.Text = "";
                    txtadd.ForeColor = Color.Black;
                }
            };
            txtadd.Leave += (s, e) =>
            {
                if (string.IsNullOrWhiteSpace(txtadd.Text))
                {
                    txtadd.Text = AddMemberPlaceholder;
                    txtadd.ForeColor = Color.Gray;
                }
            };

            txtadd.KeyDown += (s, e) =>
            {
                if (e.KeyCode == Keys.Enter)
                {
                    e.SuppressKeyPress = true;
                    btnSave_Click(btnAdd, EventArgs.Empty);
                }
            };
        }

        private void SetupDynamicMembersPanel()
        {
            panel2.BorderStyle = BorderStyle.FixedSingle;
            panel2.AutoScroll = false;

            Control[] staticControls = {
                flowLayoutPanel1, flowLayoutPanel2, flowLayoutPanel3,
                label10, label11, label16, label15, label18, label17,
                lblOwner, btnRemoveSec, btnRemovethird, label9
            };
            foreach (Control c in staticControls)
            {
                if (c != null) c.Visible = false;
            }

            lblteammember.Location = new Point(14, 12);

            flpMembers = new FlowLayoutPanel
            {
                Location = new Point(14, 48),
                Size = new Size(panel2.Width - 28, 185),
                AutoScroll = true,
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false,
                BackColor = Color.White
            };
            panel2.Controls.Add(flpMembers);

            if (!editProjectId.HasValue)
            {
                teamMembers.Clear();
                teamMembers.Add(new MemberItem
                {
                    UserID = DbHelper.CurrentUserID,
                    FullName = string.IsNullOrWhiteSpace(DbHelper.CurrentFullName) ? DbHelper.CurrentUsername : DbHelper.CurrentFullName,
                    Email = DbHelper.CurrentEmail ?? "",
                    Role = "Owner",
                    IsOwner = true
                });
                RenderMembersList();
            }
        }

        private async Task LoadProjectForEditAsync(int projId)
        {
            _cts?.Cancel();
            _cts?.Dispose();
            _cts = new CancellationTokenSource();
            CancellationToken token = _cts.Token;

            this.Text = "Edit Project";
            btnCreateProject.Text = "Save Changes";
            btnCreateProject.Enabled = false;
            btnAdd.Enabled = false;

            foreach (Control c in this.Controls)
            {
                if (c is Label lbl && lbl.Top < 45 && lbl.Left < 100)
                {
                    lbl.Text = "Edit Project";
                    break;
                }
            }

            try
            {
                EditProjectPayload payload = await Task.Run(() =>
                {
                    token.ThrowIfCancellationRequested();
                    var data = new EditProjectPayload();

                    using (SqlConnection conn = DbHelper.GetConnection())
                    {
                        conn.Open();

                        bool hasRoleCol = false;
                        using (SqlCommand colCmd = new SqlCommand("SELECT COL_LENGTH('ProjectMembers', 'Role')", conn))
                        {
                            object colLen = colCmd.ExecuteScalar();
                            hasRoleCol = colLen != null && colLen != DBNull.Value;
                        }

                        int ownerId = 0;
                        string projSql = @"SELECT ProjectName, Description, Deadline, OwnerID 
                                           FROM Projects 
                                           WHERE ProjectID = @PID";

                        using (SqlCommand cmd = new SqlCommand(projSql, conn))
                        {
                            cmd.Parameters.AddWithValue("@PID", projId);
                            using (SqlDataReader r = cmd.ExecuteReader())
                            {
                                if (r.Read())
                                {
                                    data.ProjectName = r["ProjectName"].ToString();
                                    data.Description = r["Description"] != DBNull.Value ? r["Description"].ToString() : "";
                                    data.Deadline = r["Deadline"] != DBNull.Value ? (DateTime?)Convert.ToDateTime(r["Deadline"]) : null;
                                    ownerId = Convert.ToInt32(r["OwnerID"]);
                                }
                            }
                        }

                        using (SqlCommand ownerCmd = new SqlCommand("SELECT UserID, FullName, Email FROM Users WHERE UserID = @UID", conn))
                        {
                            ownerCmd.Parameters.AddWithValue("@UID", ownerId);
                            using (SqlDataReader or = ownerCmd.ExecuteReader())
                            {
                                if (or.Read())
                                {
                                    data.Members.Add(new MemberItem
                                    {
                                        UserID = Convert.ToInt32(or["UserID"]),
                                        FullName = or["FullName"].ToString(),
                                        Email = or["Email"].ToString(),
                                        Role = "Owner",
                                        IsOwner = true
                                    });
                                }
                            }
                        }

                        string roleColSelect = hasRoleCol ? "ISNULL(PM.Role, 'Member') AS MemberRole" : "'Member' AS MemberRole";
                        string memSql = $@"SELECT U.UserID, U.FullName, U.Email, {roleColSelect}
                                           FROM ProjectMembers PM
                                           INNER JOIN Users U ON PM.UserID = U.UserID
                                           WHERE PM.ProjectID = @PID AND U.UserID <> @OwnerID
                                           ORDER BY U.FullName ASC";
                        using (SqlCommand memCmd = new SqlCommand(memSql, conn))
                        {
                            memCmd.Parameters.AddWithValue("@PID", projId);
                            memCmd.Parameters.AddWithValue("@OwnerID", ownerId);
                            using (SqlDataReader mr = memCmd.ExecuteReader())
                            {
                                while (mr.Read())
                                {
                                    int uid = Convert.ToInt32(mr["UserID"]);
                                    data.Members.Add(new MemberItem
                                    {
                                        UserID = uid,
                                        FullName = mr["FullName"].ToString(),
                                        Email = mr["Email"].ToString(),
                                        Role = mr["MemberRole"].ToString(),
                                        IsOwner = false
                                    });
                                    data.InitialIds.Add(uid);
                                }
                            }
                        }
                    }

                    return data;
                }, token);

                if (token.IsCancellationRequested || this.IsDisposed) return;

                teamMembers.Clear();
                initialMemberIds.Clear();

                if (!string.IsNullOrEmpty(payload.ProjectName))
                {
                    txtprojectname.Text = payload.ProjectName;
                    txtprojectname.ForeColor = Color.Black;
                }

                if (!string.IsNullOrWhiteSpace(payload.Description))
                {
                    txtdescripition.Text = payload.Description;
                    txtdescripition.ForeColor = Color.Black;
                }
                else
                {
                    txtdescripition.Text = DescPlaceholder;
                    txtdescripition.ForeColor = Color.Gray;
                }

                if (payload.Deadline.HasValue)
                    dtpDeadline.Value = payload.Deadline.Value;

                teamMembers.AddRange(payload.Members);
                foreach (int id in payload.InitialIds)
                    initialMemberIds.Add(id);

                RenderMembersList();
            }
            catch (OperationCanceledException) { }
            catch (SqlException ex)
            {
                if (!this.IsDisposed)
                    MessageBox.Show("Error loading project details: " + ex.Message, "Database Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                if (!this.IsDisposed)
                {
                    btnCreateProject.Enabled = true;
                    btnAdd.Enabled = true;
                }
            }
        }

        private void RenderMembersList()
        {
            flpMembers.SuspendLayout();
            flpMembers.Controls.Clear();

            int rowWidth = flpMembers.ClientSize.Width - 18;

            foreach (var member in teamMembers)
            {
                Panel row = new Panel
                {
                    Size = new Size(rowWidth, 54),
                    Margin = new Padding(0, 0, 0, 6),
                    BackColor = Color.White
                };

                string initial = !string.IsNullOrWhiteSpace(member.FullName)
                    ? member.FullName.Substring(0, 1).ToUpper()
                    : "?";

                Label avatar = new Label
                {
                    Text = initial,
                    Size = new Size(42, 42),
                    Location = new Point(2, 6),
                    BackColor = member.IsOwner ? Color.FromArgb(219, 234, 254) : Color.FromArgb(226, 232, 240),
                    ForeColor = member.IsOwner ? Color.FromArgb(30, 64, 175) : Color.FromArgb(30, 41, 59),
                    Font = new Font("Segoe UI", 12F, FontStyle.Bold),
                    TextAlign = ContentAlignment.MiddleCenter
                };

                Label lblName = new Label
                {
                    Text = member.FullName,
                    Font = new Font("Segoe UI Semibold", 10F, FontStyle.Bold),
                    ForeColor = Color.FromArgb(15, 23, 42),
                    Location = new Point(54, 6),
                    AutoSize = true
                };

                Label lblMail = new Label
                {
                    Text = member.Email,
                    Font = new Font("Segoe UI", 8.5F, FontStyle.Regular),
                    ForeColor = Color.FromArgb(100, 116, 139),
                    Location = new Point(54, 28),
                    AutoSize = true
                };

                row.Controls.Add(avatar);
                row.Controls.Add(lblName);
                row.Controls.Add(lblMail);

                if (member.IsOwner)
                {
                    Label lblRole = new Label
                    {
                        Text = "Owner",
                        Font = new Font("Segoe UI Semibold", 9F, FontStyle.Bold),
                        ForeColor = Color.FromArgb(100, 116, 139),
                        AutoSize = true,
                        Top = 17
                    };
                    lblRole.Left = rowWidth - lblRole.Width - 10;
                    row.Controls.Add(lblRole);
                }
                else
                {
                    Button btnRemove = new Button
                    {
                        Text = "Remove",
                        Size = new Size(78, 32),
                        Top = 11,
                        Left = rowWidth - 84,
                        BackColor = Color.White,
                        ForeColor = Color.FromArgb(71, 85, 105),
                        FlatStyle = FlatStyle.Flat,
                        Font = new Font("Segoe UI", 8.8F),
                        Cursor = Cursors.Hand
                    };
                    btnRemove.FlatAppearance.BorderColor = Color.FromArgb(203, 213, 225);
                    btnRemove.Click += (s, e) =>
                    {
                        teamMembers.Remove(member);
                        RenderMembersList();
                    };
                    row.Controls.Add(btnRemove);
                }

                flpMembers.Controls.Add(row);
            }

            flpMembers.ResumeLayout();
        }

        private async void btnSave_Click(object sender, EventArgs e)
        {
            string input = txtadd.Text.Trim();
            if (string.IsNullOrEmpty(input) || input == AddMemberPlaceholder)
            {
                MessageBox.Show("Please enter a username or email address.", "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                txtadd.Focus();
                return;
            }

            btnAdd.Enabled = false;
            string originalText = btnAdd.Text;
            btnAdd.Text = "Searching...";

            try
            {
                MemberItem foundMember = await Task.Run(() =>
                {
                    using (SqlConnection conn = DbHelper.GetConnection())
                    {
                        string query = @"SELECT TOP 1 UserID, FullName, Email 
                                         FROM Users 
                                         WHERE LOWER(Username) = LOWER(@Input) OR LOWER(Email) = LOWER(@Input)";

                        using (SqlCommand cmd = new SqlCommand(query, conn))
                        {
                            cmd.Parameters.AddWithValue("@Input", input);
                            conn.Open();

                            using (SqlDataReader r = cmd.ExecuteReader())
                            {
                                if (r.Read())
                                {
                                    return new MemberItem
                                    {
                                        UserID = Convert.ToInt32(r["UserID"]),
                                        FullName = r["FullName"].ToString(),
                                        Email = r["Email"].ToString(),
                                        Role = "Member",
                                        IsOwner = false
                                    };
                                }
                            }
                        }
                    }
                    return null;
                });

                if (foundMember == null)
                {
                    MessageBox.Show("No user found with that username or email.", "User Not Found", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }

                if (teamMembers.Any(m => m.UserID == foundMember.UserID))
                {
                    MessageBox.Show("This user is already in the team list.", "Duplicate Member", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }

                teamMembers.Add(foundMember);
                txtadd.Text = "";
                RenderMembersList();
            }
            catch (SqlException ex)
            {
                MessageBox.Show("Database error while searching user: " + ex.Message, "Database Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                if (!this.IsDisposed)
                {
                    btnAdd.Text = originalText;
                    btnAdd.Enabled = true;
                }
            }
        }

        private async void btnCreateProject_Click(object sender, EventArgs e)
        {
            string projName = txtprojectname.Text.Trim();
            if (string.IsNullOrEmpty(projName) || projName == NamePlaceholder)
            {
                MessageBox.Show("Please enter a project name.", "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                txtprojectname.Focus();
                return;
            }

            string description = txtdescripition.Text.Trim();
            if (description == DescPlaceholder)
                description = "";

            DateTime deadline = dtpDeadline.Value.Date;

            var nonOwnerMembersSnapshot = teamMembers.Where(m => !m.IsOwner).ToList();
            var initialIdsSnapshot = new HashSet<int>(initialMemberIds);

            btnCreateProject.Enabled = false;
            string originalText = btnCreateProject.Text;
            btnCreateProject.Text = editProjectId.HasValue ? "Saving..." : "Creating...";

            try
            {
                await Task.Run(() =>
                {
                    using (SqlConnection conn = DbHelper.GetConnection())
                    {
                        conn.Open();

                        bool hasRoleCol = false;
                        using (SqlCommand colCmd = new SqlCommand("SELECT COL_LENGTH('ProjectMembers', 'Role')", conn))
                        {
                            object colLen = colCmd.ExecuteScalar();
                            hasRoleCol = colLen != null && colLen != DBNull.Value;
                        }

                        using (SqlTransaction trans = conn.BeginTransaction())
                        {
                            try
                            {
                                string senderName = string.IsNullOrWhiteSpace(DbHelper.CurrentFullName) ? "Someone" : DbHelper.CurrentFullName;

                                if (editProjectId.HasValue)
                                {
                                    string updateProjQuery = @"UPDATE Projects 
                                                               SET ProjectName = @Name, 
                                                                   Description = @Desc, 
                                                                   Deadline = @Deadline 
                                                               WHERE ProjectID = @PID";

                                    using (SqlCommand upCmd = new SqlCommand(updateProjQuery, conn, trans))
                                    {
                                        upCmd.Parameters.AddWithValue("@Name", projName);
                                        upCmd.Parameters.AddWithValue("@Desc", string.IsNullOrEmpty(description) ? (object)DBNull.Value : description);
                                        upCmd.Parameters.AddWithValue("@Deadline", deadline);
                                        upCmd.Parameters.AddWithValue("@PID", editProjectId.Value);
                                        upCmd.ExecuteNonQuery();
                                    }

                                    var currentNonOwnerIds = new HashSet<int>(nonOwnerMembersSnapshot.Select(m => m.UserID));
                                    var addedIds = currentNonOwnerIds.Except(initialIdsSnapshot).ToList();
                                    var removedIds = initialIdsSnapshot.Except(currentNonOwnerIds).ToList();

                                    foreach (int remId in removedIds)
                                    {
                                        using (SqlCommand delCmd = new SqlCommand("DELETE FROM ProjectMembers WHERE ProjectID = @PID AND UserID = @UID", conn, trans))
                                        {
                                            delCmd.Parameters.AddWithValue("@PID", editProjectId.Value);
                                            delCmd.Parameters.AddWithValue("@UID", remId);
                                            delCmd.ExecuteNonQuery();
                                        }
                                    }

                                    string insMemSql = hasRoleCol
                                        ? "INSERT INTO ProjectMembers (ProjectID, UserID, Role) VALUES (@PID, @UID, 'Member')"
                                        : "INSERT INTO ProjectMembers (ProjectID, UserID) VALUES (@PID, @UID)";

                                    foreach (int addId in addedIds)
                                    {
                                        using (SqlCommand insCmd = new SqlCommand(insMemSql, conn, trans))
                                        {
                                            insCmd.Parameters.AddWithValue("@PID", editProjectId.Value);
                                            insCmd.Parameters.AddWithValue("@UID", addId);
                                            insCmd.ExecuteNonQuery();
                                        }

                                        using (SqlCommand notifCmd = new SqlCommand(@"
                                            INSERT INTO Notifications (UserID, Title, Details, Category, IsRead, CreatedAt)
                                            VALUES (@UserID, @Title, @Details, 'Project', 0, GETDATE())", conn, trans))
                                        {
                                            notifCmd.Parameters.AddWithValue("@UserID", addId);
                                            notifCmd.Parameters.AddWithValue("@Title", $"{senderName} added you to a project");
                                            notifCmd.Parameters.AddWithValue("@Details", $"You are now a member of \"{projName}\"");
                                            notifCmd.ExecuteNonQuery();
                                        }
                                    }
                                }
                                else
                                {
                                    string insertProjQuery = @"INSERT INTO Projects (ProjectName, Description, Deadline, OwnerID)
                                                               OUTPUT INSERTED.ProjectID
                                                               VALUES (@Name, @Desc, @Deadline, @OwnerID)";

                                    int newProjectId;
                                    using (SqlCommand cmd = new SqlCommand(insertProjQuery, conn, trans))
                                    {
                                        cmd.Parameters.AddWithValue("@Name", projName);
                                        cmd.Parameters.AddWithValue("@Desc", string.IsNullOrEmpty(description) ? (object)DBNull.Value : description);
                                        cmd.Parameters.AddWithValue("@Deadline", deadline);
                                        cmd.Parameters.AddWithValue("@OwnerID", DbHelper.CurrentUserID);

                                        newProjectId = Convert.ToInt32(cmd.ExecuteScalar());
                                    }

                                    string insMemSql = hasRoleCol
                                        ? "INSERT INTO ProjectMembers (ProjectID, UserID, Role) VALUES (@ProjectID, @UserID, 'Member')"
                                        : "INSERT INTO ProjectMembers (ProjectID, UserID) VALUES (@ProjectID, @UserID)";

                                    foreach (var member in nonOwnerMembersSnapshot)
                                    {
                                        using (SqlCommand memCmd = new SqlCommand(insMemSql, conn, trans))
                                        {
                                            memCmd.Parameters.AddWithValue("@ProjectID", newProjectId);
                                            memCmd.Parameters.AddWithValue("@UserID", member.UserID);
                                            memCmd.ExecuteNonQuery();
                                        }

                                        using (SqlCommand notifCmd = new SqlCommand(@"
                                            INSERT INTO Notifications (UserID, Title, Details, Category, IsRead, CreatedAt)
                                            VALUES (@UserID, @Title, @Details, 'Project', 0, GETDATE())", conn, trans))
                                        {
                                            notifCmd.Parameters.AddWithValue("@UserID", member.UserID);
                                            notifCmd.Parameters.AddWithValue("@Title", $"{senderName} added you to a project");
                                            notifCmd.Parameters.AddWithValue("@Details", $"You are now a member of \"{projName}\"");
                                            notifCmd.ExecuteNonQuery();
                                        }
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

                string msg = editProjectId.HasValue
                    ? "The Project has been updated successfully!"
                    : "The Project has been created successfully!";
                MessageBox.Show(msg, "Success", MessageBoxButtons.OK, MessageBoxIcon.Information);
                this.DialogResult = DialogResult.OK;
                this.Close();
            }
            catch (SqlException ex)
            {
                MessageBox.Show("Database error while saving project: " + ex.Message, "Database Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                if (!this.IsDisposed)
                {
                    btnCreateProject.Text = originalText;
                    btnCreateProject.Enabled = true;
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

        private void txtprojectname_Enter(object sender, EventArgs e)
        {
            if (txtprojectname.Text == NamePlaceholder)
            {
                txtprojectname.Text = "";
                txtprojectname.ForeColor = Color.Black;
            }
        }

        private void txtprojectname_Leave(object sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(txtprojectname.Text))
            {
                txtprojectname.Text = NamePlaceholder;
                txtprojectname.ForeColor = Color.Gray;
            }
        }

        private void label8_Click(object sender, EventArgs e) { }
        private void lblnewtask_Click(object sender, EventArgs e) { }
        private void label17_Click(object sender, EventArgs e) { }
        private void panel2_Paint(object sender, PaintEventArgs e) { }
        private void label25_Click(object sender, EventArgs e) { }
        private void txtprojectname_TextChanged(object sender, EventArgs e) { }
        private void New_Project_Load(object sender, EventArgs e) { }
    }
}