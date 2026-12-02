using Microsoft.Data.SqlClient;
using System;
using System.Drawing;
using System.Windows.Forms;

namespace Task_Mangement
{
    public partial class Notifications : Form
    {
        private string currentFilter = "All";

        public Notifications()
        {
            InitializeComponent();
            FixResponsiveLayout();
            this.Resize += (s, e) => AdjustCardsWidth();
            flpNotifications.Resize += (s, e) => AdjustCardsWidth();

            WireUpButtons();
            LoadNotifications("All");
        }

        private void FixResponsiveLayout()
        {
            if (!this.TopLevel)
            {
                this.Dock = DockStyle.Fill;
            }

            int containerWidth = (this.Parent != null) ? this.Parent.ClientSize.Width : this.ClientSize.Width;
            int leftMargin = 24;
            int rightMargin = 28;
            int targetWidth = containerWidth - leftMargin - rightMargin;

            if (targetWidth < 500) targetWidth = 750;

            flpNotifications.AutoSize = false;
            flpNotifications.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left;
            flpNotifications.Location = new Point(leftMargin, flpNotifications.Top);
            flpNotifications.Size = new Size(targetWidth, this.ClientSize.Height - flpNotifications.Top - 20);
            flpNotifications.AutoScroll = true;
            flpNotifications.WrapContents = false;
            flpNotifications.FlowDirection = FlowDirection.TopDown;

            int rightEdge = leftMargin + targetWidth;
            btnClearAll.Anchor = AnchorStyles.Top | AnchorStyles.Left;
            btnMarkAllRead.Anchor = AnchorStyles.Top | AnchorStyles.Left;

            btnClearAll.Left = rightEdge - btnClearAll.Width;
            btnMarkAllRead.Left = btnClearAll.Left - btnMarkAllRead.Width - 10;
        }

        private void AdjustCardsWidth()
        {
            int containerWidth = (this.Parent != null) ? this.Parent.ClientSize.Width : this.ClientSize.Width;
            int leftMargin = 24;
            int rightMargin = 28;
            int targetWidth = containerWidth - leftMargin - rightMargin;

            if (targetWidth < 500) return;

            flpNotifications.Left = leftMargin;
            flpNotifications.Width = targetWidth;
            flpNotifications.Height = this.ClientSize.Height - flpNotifications.Top - 20;

            int rightEdge = leftMargin + targetWidth;
            btnClearAll.Left = rightEdge - btnClearAll.Width;
            btnMarkAllRead.Left = btnClearAll.Left - btnMarkAllRead.Width - 10;

            int cardWidth = targetWidth - 22;

            foreach (Control ctrl in flpNotifications.Controls)
            {
                if (ctrl is Panel card)
                {
                    card.Width = cardWidth;
                    PositionCardActionButtons(card);
                }
            }
        }

        // تثبيت Mark as read فوق و Dismiss تحتها بمحاذاة اليمين زي الصورة
        private void PositionCardActionButtons(Panel card)
        {
            Control lblRead = card.Controls["lblCardRead"];
            Control lblDismiss = card.Controls["lblCardDismiss"];
            int rightPadding = 20;

            if (lblRead != null)
            {
                lblRead.Left = card.Width - lblRead.Width - rightPadding;
            }

            if (lblDismiss != null)
            {
                lblDismiss.Left = card.Width - lblDismiss.Width - rightPadding;
            }
        }

        private void WireUpButtons()
        {
            btnFilterAll.Click += (s, e) => LoadNotifications("All");
            btnFilterUnread.Click += (s, e) => LoadNotifications("Unread");
            btnFilterAssigned.Click += (s, e) => LoadNotifications("Assigned");
            btnFilterCompleted.Click += (s, e) => LoadNotifications("Completed");
            btnFilterDeadlines.Click += (s, e) => LoadNotifications("Deadline");
            btnFilterProjects.Click += (s, e) => LoadNotifications("Project");

            btnMarkAllRead.Click += btnMarkAllRead_Click;
            btnClearAll.Click += btnClearAll_Click;
        }

        private void LoadNotifications(string filter)
        {
            currentFilter = filter;
            HighlightActiveFilterButton(filter);
            flpNotifications.Controls.Clear();

            try
            {
                using (SqlConnection conn = DbHelper.GetConnection())
                {
                    conn.Open();

                    string countQuery = "SELECT COUNT(*) FROM Notifications WHERE UserID = @UserID AND IsRead = 0";
                    using (SqlCommand countCmd = new SqlCommand(countQuery, conn))
                    {
                        countCmd.Parameters.AddWithValue("@UserID", DbHelper.CurrentUserID);
                        int unread = Convert.ToInt32(countCmd.ExecuteScalar());
                        lblUnreadCount.Text = unread + " unread";
                    }

                    string query = "SELECT NotificationID, Title, Details, Category, IsRead, CreatedAt FROM Notifications WHERE UserID = @UserID";

                    if (filter == "Unread")
                        query += " AND IsRead = 0";
                    else if (filter != "All")
                        query += " AND Category = @Category";

                    query += " ORDER BY CreatedAt DESC";

                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@UserID", DbHelper.CurrentUserID);
                        if (filter != "All" && filter != "Unread")
                        {
                            cmd.Parameters.AddWithValue("@Category", filter);
                        }

                        using (SqlDataReader reader = cmd.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                int notifId = Convert.ToInt32(reader["NotificationID"]);
                                string title = reader["Title"].ToString();
                                string details = reader["Details"].ToString();
                                string category = reader["Category"].ToString();
                                bool isRead = Convert.ToBoolean(reader["IsRead"]);
                                DateTime createdAt = Convert.ToDateTime(reader["CreatedAt"]);

                                Panel card = CreateNotificationCard(notifId, title, details, category, isRead, createdAt);
                                flpNotifications.Controls.Add(card);
                            }
                        }
                    }
                }
            }
            catch (SqlException ex)
            {
                MessageBox.Show("Error loading notifications: " + ex.Message, "Database Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }

            AdjustCardsWidth();

            if (Application.OpenForms["MainBarForm"] is MainBarForm mainBar)
            {
                mainBar.UpdateNotificationBadge();
            }
        }

        private void HighlightActiveFilterButton(string filter)
        {
            Button[] filterButtons = { btnFilterAll, btnFilterUnread, btnFilterAssigned, btnFilterCompleted, btnFilterDeadlines, btnFilterProjects };

            foreach (Button btn in filterButtons)
            {
                btn.BackColor = Color.White;
                btn.ForeColor = Color.FromArgb(71, 85, 105);
            }

            Button activeBtn = btnFilterAll;
            if (filter == "Unread") activeBtn = btnFilterUnread;
            else if (filter == "Assigned") activeBtn = btnFilterAssigned;
            else if (filter == "Completed") activeBtn = btnFilterCompleted;
            else if (filter == "Deadline") activeBtn = btnFilterDeadlines;
            else if (filter == "Project") activeBtn = btnFilterProjects;

            activeBtn.BackColor = Color.FromArgb(37, 99, 235);
            activeBtn.ForeColor = Color.White;
        }

        private void MarkSingleAsRead(int notifId)
        {
            try
            {
                using (SqlConnection conn = DbHelper.GetConnection())
                {
                    string query = "UPDATE Notifications SET IsRead = 1 WHERE NotificationID = @ID";
                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@ID", notifId);
                        conn.Open();
                        cmd.ExecuteNonQuery();
                    }
                }
                LoadNotifications(currentFilter);
            }
            catch (SqlException ex)
            {
                MessageBox.Show("Error updating notification: " + ex.Message, "Database Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void DeleteSingleNotification(int notifId)
        {
            try
            {
                using (SqlConnection conn = DbHelper.GetConnection())
                {
                    string query = "DELETE FROM Notifications WHERE NotificationID = @ID";
                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@ID", notifId);
                        conn.Open();
                        cmd.ExecuteNonQuery();
                    }
                }
                LoadNotifications(currentFilter);
            }
            catch (SqlException ex)
            {
                MessageBox.Show("Error deleting notification: " + ex.Message, "Database Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void btnMarkAllRead_Click(object sender, EventArgs e)
        {
            try
            {
                using (SqlConnection conn = DbHelper.GetConnection())
                {
                    string query = "UPDATE Notifications SET IsRead = 1 WHERE UserID = @UserID AND IsRead = 0";
                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@UserID", DbHelper.CurrentUserID);
                        conn.Open();
                        cmd.ExecuteNonQuery();
                    }
                }
                LoadNotifications(currentFilter);
            }
            catch (SqlException ex)
            {
                MessageBox.Show("Error: " + ex.Message, "Database Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void btnClearAll_Click(object sender, EventArgs e)
        {
            DialogResult confirm = MessageBox.Show("Are you sure you want to clear all notifications?", "Confirm Clear", MessageBoxButtons.YesNo, MessageBoxIcon.Warning);
            if (confirm != DialogResult.Yes) return;

            try
            {
                using (SqlConnection conn = DbHelper.GetConnection())
                {
                    string query = "DELETE FROM Notifications WHERE UserID = @UserID";
                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@UserID", DbHelper.CurrentUserID);
                        conn.Open();
                        cmd.ExecuteNonQuery();
                    }
                }
                LoadNotifications(currentFilter);
            }
            catch (SqlException ex)
            {
                MessageBox.Show("Error: " + ex.Message, "Database Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private Panel CreateNotificationCard(int notifId, string title, string details, string category, bool isRead, DateTime createdAt)
        {
            int initialWidth = Math.Max(500, flpNotifications.Width - 22);

            Panel card = new Panel
            {
                BackColor = Color.White,
                BorderStyle = BorderStyle.FixedSingle,
                Margin = new Padding(0, 0, 0, 12),
                Size = new Size(initialWidth, 105)
            };

            if (!isRead)
            {
                Label dot = new Label
                {
                    AutoSize = true,
                    Font = new Font("Segoe UI", 9F),
                    ForeColor = Color.FromArgb(37, 99, 235),
                    Location = new Point(13, 39),
                    Text = "●"
                };
                card.Controls.Add(dot);
            }

            Label icon = new Label
            {
                Font = new Font("Segoe UI", 11F, FontStyle.Bold),
                Location = new Point(43, 30),
                Size = new Size(43, 39),
                TextAlign = ContentAlignment.MiddleCenter
            };

            Label lblTitle = new Label
            {
                AutoSize = true,
                Font = new Font("Segoe UI", 10F, isRead ? FontStyle.Regular : FontStyle.Bold),
                ForeColor = Color.FromArgb(15, 23, 42),
                Location = new Point(104, 15),
                Text = title
            };

            Label lblDesc = new Label
            {
                AutoSize = true,
                Font = new Font("Segoe UI", 9F),
                ForeColor = Color.FromArgb(100, 116, 139),
                Location = new Point(104, 42),
                Text = details
            };

            Label badge = new Label
            {
                AutoSize = true,
                Font = new Font("Segoe UI Semibold", 8F, FontStyle.Bold),
                Location = new Point(107, 71),
                Padding = new Padding(7, 1, 7, 1),
                Text = category
            };

            Label lblTime = new Label
            {
                AutoSize = true,
                Font = new Font("Segoe UI", 8.5F),
                ForeColor = Color.FromArgb(148, 163, 184),
                Location = new Point(207, 73),
                Text = createdAt.ToString("MMM dd, hh:mm tt")
            };

            // Mark as read (أزرق نظيف بدون برواز - يظهر فقط لغير المقروء)
            if (!isRead)
            {
                Label lblCardRead = new Label
                {
                    Name = "lblCardRead",
                    AutoSize = true,
                    Text = "Mark as read",
                    Top = 26,
                    Font = new Font("Segoe UI", 9F, FontStyle.Regular),
                    ForeColor = Color.FromArgb(37, 99, 235),
                    Cursor = Cursors.Hand
                };
                lblCardRead.MouseEnter += (s, e) => lblCardRead.Font = new Font("Segoe UI", 9F, FontStyle.Underline);
                lblCardRead.MouseLeave += (s, e) => lblCardRead.Font = new Font("Segoe UI", 9F, FontStyle.Regular);
                lblCardRead.Click += (s, e) => MarkSingleAsRead(notifId);
                card.Controls.Add(lblCardRead);
            }

            // Dismiss (رمادي هادي بدون برواز لحذف الإشعار)
            Label lblCardDismiss = new Label
            {
                Name = "lblCardDismiss",
                AutoSize = true,
                Text = "Dismiss",
                Top = isRead ? 42 : 56,
                Font = new Font("Segoe UI", 8.5F, FontStyle.Regular),
                ForeColor = Color.FromArgb(100, 116, 139),
                Cursor = Cursors.Hand
            };
            lblCardDismiss.MouseEnter += (s, e) => lblCardDismiss.ForeColor = Color.FromArgb(220, 38, 38);
            lblCardDismiss.MouseLeave += (s, e) => lblCardDismiss.ForeColor = Color.FromArgb(100, 116, 139);
            lblCardDismiss.Click += (s, e) => DeleteSingleNotification(notifId);
            card.Controls.Add(lblCardDismiss);

            StyleBadgeAndIcon(category, badge, icon);

            card.Controls.Add(icon);
            card.Controls.Add(lblTitle);
            card.Controls.Add(lblDesc);
            card.Controls.Add(badge);
            card.Controls.Add(lblTime);

            PositionCardActionButtons(card);

            return card;
        }

        private void StyleBadgeAndIcon(string category, Label badge, Label icon)
        {
            if (category == "Completed")
            {
                badge.BackColor = icon.BackColor = Color.FromArgb(220, 252, 231);
                badge.ForeColor = icon.ForeColor = Color.FromArgb(22, 101, 52);
                icon.Text = "✓";
            }
            else if (category == "Deadline")
            {
                badge.BackColor = icon.BackColor = Color.FromArgb(254, 243, 199);
                badge.ForeColor = icon.ForeColor = Color.FromArgb(180, 83, 9);
                icon.Text = "!";
            }
            else if (category == "Project")
            {
                badge.BackColor = icon.BackColor = Color.FromArgb(243, 232, 255);
                badge.ForeColor = icon.ForeColor = Color.FromArgb(107, 33, 168);
                icon.Text = "+";
            }
            else if (category == "Overdue")
            {
                badge.BackColor = icon.BackColor = Color.FromArgb(254, 226, 226);
                badge.ForeColor = icon.ForeColor = Color.FromArgb(185, 28, 28);
                icon.Text = "!";
            }
            else
            {
                badge.BackColor = icon.BackColor = Color.FromArgb(219, 234, 254);
                badge.ForeColor = icon.ForeColor = Color.FromArgb(30, 64, 175);
                icon.Text = "→";
            }
        }

        private void Notifications_Load(object sender, EventArgs e)
        {
            FixResponsiveLayout();
            AdjustCardsWidth();
        }

        private void btnFilterCompleted_Click(object sender, EventArgs e) { }
        private void card1_Paint(object sender, PaintEventArgs e) { }
        private void btnNavDashboard_Click(object sender, EventArgs e) { }
        private void btnProjects_Click(object sender, EventArgs e) { }
        private void btnWorkFlowBoard_Click(object sender, EventArgs e) { }
        private void btnNotifications_Click(object sender, EventArgs e) { }
        private void btnProfile_Click(object sender, EventArgs e) { }

        private void btnSignOut_Click(object sender, EventArgs e)
        {
            this.DialogResult = DialogResult.Yes;
            this.Close();
        }
    }
}