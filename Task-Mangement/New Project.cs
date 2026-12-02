using Microsoft.Data.SqlClient;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace Task_Mangement
{
    public partial class New_Project : Form
    {
        private const string NamePlaceholder = "CS312 Project";
        private const string DescPlaceholder = "Windows Form app ,TCP, Database";
        private const string AddMemberPlaceholder = "Add member by user name or email";

        private FlowLayoutPanel flpMembers;
        private readonly List<MemberItem> teamMembers = new List<MemberItem>();

        private class MemberItem
        {
            public int UserID { get; set; }
            public string FullName { get; set; }
            public string Email { get; set; }
            public bool IsOwner { get; set; }
        }

        public New_Project()
        {
            InitializeComponent();
            SetupFormDefaults();
            SetupDynamicMembersPanel();
        }

        private void SetupFormDefaults()
        {
            this.StartPosition = FormStartPosition.CenterParent;
            this.FormBorderStyle = FormBorderStyle.FixedDialog;
            this.MaximizeBox = false;

            // تفعيل الـ Placeholder لوصف المشروع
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

            // تفعيل الـ Placeholder لخانة إضافة عضو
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

            // السماح بالإضافة بالضغط على Enter جوه خانة txtadd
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

            // إخفاء العناصر الثابتة اللي في الـ Designer جوه panel2 مع الإبقاء على lblteammember و txtadd و btnAdd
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

            // إضافة المستخدم الحالي كـ Owner افتراضياً
            teamMembers.Clear();
            teamMembers.Add(new MemberItem
            {
                UserID = DbHelper.CurrentUserID,
                FullName = string.IsNullOrWhiteSpace(DbHelper.CurrentFullName) ? DbHelper.CurrentUsername : DbHelper.CurrentFullName,
                Email = DbHelper.CurrentEmail ?? "",
                IsOwner = true
            });

            RenderMembersList();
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

        // زرار Add (مربوط في الـ Designer بحدث btnSave_Click)
        private void btnSave_Click(object sender, EventArgs e)
        {
            string input = txtadd.Text.Trim();
            if (string.IsNullOrEmpty(input) || input == AddMemberPlaceholder)
            {
                MessageBox.Show("Please enter a username or email address.", "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                txtadd.Focus();
                return;
            }

            try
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
                            if (!r.Read())
                            {
                                MessageBox.Show("No user found with that username or email.", "User Not Found", MessageBoxButtons.OK, MessageBoxIcon.Information);
                                return;
                            }

                            int foundId = Convert.ToInt32(r["UserID"]);
                            string foundName = r["FullName"].ToString();
                            string foundEmail = r["Email"].ToString();

                            if (teamMembers.Any(m => m.UserID == foundId))
                            {
                                MessageBox.Show("This user is already in the team list.", "Duplicate Member", MessageBoxButtons.OK, MessageBoxIcon.Information);
                                return;
                            }

                            teamMembers.Add(new MemberItem
                            {
                                UserID = foundId,
                                FullName = foundName,
                                Email = foundEmail,
                                IsOwner = false
                            });
                        }
                    }
                }

                txtadd.Text = "";
                RenderMembersList();
            }
            catch (SqlException ex)
            {
                MessageBox.Show("Database error while searching user: " + ex.Message, "Database Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        // زرار Create Project
        private void btnCreateProject_Click(object sender, EventArgs e)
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

            try
            {
                using (SqlConnection conn = DbHelper.GetConnection())
                {
                    conn.Open();
                    using (SqlTransaction trans = conn.BeginTransaction())
                    {
                        try
                        {
                            // 1. إدخال المشروع الجديد واسترجاع الـ ProjectID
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

                            // 2. إضافة الأعضاء في ProjectMembers وإرسال إشعار لكل عضو
                            string senderName = string.IsNullOrWhiteSpace(DbHelper.CurrentFullName) ? "Someone" : DbHelper.CurrentFullName;

                            foreach (var member in teamMembers.Where(m => !m.IsOwner))
                            {
                                string insertMemberQuery = @"INSERT INTO ProjectMembers (ProjectID, UserID)
                                                             VALUES (@ProjectID, @UserID)";
                                using (SqlCommand memCmd = new SqlCommand(insertMemberQuery, conn, trans))
                                {
                                    memCmd.Parameters.AddWithValue("@ProjectID", newProjectId);
                                    memCmd.Parameters.AddWithValue("@UserID", member.UserID);
                                    memCmd.ExecuteNonQuery();
                                }

                                string notifTitle = $"{senderName} added you to a project";
                                string notifDetails = $"You are now a member of \"{projName}\"";

                                string insertNotifQuery = @"INSERT INTO Notifications (UserID, Title, Details, Category, IsRead, CreatedAt)
                                                            VALUES (@UserID, @Title, @Details, 'Project', 0, GETDATE())";
                                using (SqlCommand notifCmd = new SqlCommand(insertNotifQuery, conn, trans))
                                {
                                    notifCmd.Parameters.AddWithValue("@UserID", member.UserID);
                                    notifCmd.Parameters.AddWithValue("@Title", notifTitle);
                                    notifCmd.Parameters.AddWithValue("@Details", notifDetails);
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

                MessageBox.Show("The Project has been created successfully!", "Success", MessageBoxButtons.OK, MessageBoxIcon.Information);
                this.DialogResult = DialogResult.OK;
                this.Close();
            }
            catch (SqlException ex)
            {
                MessageBox.Show("Database error while creating project: " + ex.Message, "Database Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void btnCancel_Click(object sender, EventArgs e)
        {
            this.DialogResult = DialogResult.Cancel;
            this.Close();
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

        private void lblnewtask_Click(object sender, EventArgs e) { }
        private void label8_Click(object sender, EventArgs e) { }
        private void label17_Click(object sender, EventArgs e) { }
        private void panel2_Paint(object sender, PaintEventArgs e) { }
        private void label25_Click(object sender, EventArgs e) { }
        private void txtprojectname_TextChanged(object sender, EventArgs e) { }
        private void New_Project_Load(object sender, EventArgs e) { }
    }
}