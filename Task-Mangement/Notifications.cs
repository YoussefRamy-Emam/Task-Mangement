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
    public partial class Notifications : Form
    {
        private string currentFilter = "All";
        private readonly List<NotificationItem> _cachedNotifications = new List<NotificationItem>();
        private readonly object _syncLock = new object();

        private CancellationTokenSource _loadCts;
        private bool _isLoadingNotifications = false;

        private Button btnRefreshNotif;
        private Button btnCancelNotif;
        private ProgressBar pbAsyncNotif;
        private Label lblAsyncStatus;

        private class NotificationItem
        {
            public int NotificationID { get; set; }
            public string Title { get; set; }
            public string Details { get; set; }
            public string Category { get; set; }
            public bool IsRead { get; set; }
            public DateTime CreatedAt { get; set; }
        }

        private class NotifProgressInfo
        {
            public int Percentage { get; set; }
            public string Message { get; set; }
        }

        public Notifications()
        {
            InitializeComponent();
            SetupMultithreadingControls();
            FixResponsiveLayout(showProgressUi: false);
            this.Resize += (s, e) => AdjustCardsWidth(_isLoadingNotifications && pbAsyncNotif.Visible);
            flpNotifications.Resize += (s, e) => AdjustCardsWidth(_isLoadingNotifications && pbAsyncNotif.Visible);

            WireUpButtons();
            _ = LoadNotificationsAsync("All", showProgressUi: false, cancelPrevious: true);
        }

        private void SetupMultithreadingControls()
        {
            btnRefreshNotif = new Button
            {
                Text = "Refresh",
                Size = new Size(88, 42),
                Top = btnClearAll.Top,
                BackColor = Color.FromArgb(37, 99, 235),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI Semibold", 9F, FontStyle.Bold),
                Cursor = Cursors.Hand
            };
            btnRefreshNotif.FlatAppearance.BorderSize = 0;
            btnRefreshNotif.Click += async (s, e) =>
                await LoadNotificationsAsync(currentFilter, showProgressUi: true, cancelPrevious: false);

            btnCancelNotif = new Button
            {
                Text = "Cancel",
                Size = new Size(78, 42),
                Top = btnClearAll.Top,
                BackColor = Color.FromArgb(220, 38, 38),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI Semibold", 9F, FontStyle.Bold),
                Cursor = Cursors.Hand,
                Visible = false
            };
            btnCancelNotif.FlatAppearance.BorderSize = 0;
            btnCancelNotif.Click += (s, e) =>
            {
                if (_loadCts != null && !_loadCts.IsCancellationRequested)
                {
                    UpdateStatusSafely(pbAsyncNotif.Value, "Cancelling...", Color.FromArgb(217, 119, 6));
                    _loadCts.Cancel();
                }
            };

            pbAsyncNotif = new ProgressBar
            {
                Size = new Size(190, 12),
                Minimum = 0,
                Maximum = 100,
                Value = 0,
                Visible = false
            };

            lblAsyncStatus = new Label
            {
                Text = "Refreshing...",
                Size = new Size(155, 18),
                Font = new Font("Segoe UI Semibold", 8.5F, FontStyle.Bold),
                ForeColor = Color.FromArgb(37, 99, 235),
                TextAlign = ContentAlignment.MiddleRight,
                Visible = false
            };

            pnlMainNotif.Controls.Add(btnRefreshNotif);
            pnlMainNotif.Controls.Add(btnCancelNotif);
            pnlMainNotif.Controls.Add(pbAsyncNotif);
            pnlMainNotif.Controls.Add(lblAsyncStatus);
        }

        private void FixResponsiveLayout(bool showProgressUi = false)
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

            btnClearAll.Anchor = AnchorStyles.Top | AnchorStyles.Left;
            btnMarkAllRead.Anchor = AnchorStyles.Top | AnchorStyles.Left;

            LayoutHeaderActions(leftMargin + targetWidth, showProgressUi);
        }

        private void LayoutHeaderActions(int rightEdge, bool showProgressUi)
        {
            int cursor = rightEdge;

            if (btnCancelNotif != null)
            {
                btnCancelNotif.Visible = showProgressUi;
                if (showProgressUi)
                {
                    cursor -= btnCancelNotif.Width;
                    btnCancelNotif.Left = cursor;
                    cursor -= 8;
                }
            }

            btnClearAll.Left = cursor - btnClearAll.Width;
            cursor = btnClearAll.Left - 10;

            btnMarkAllRead.Left = cursor - btnMarkAllRead.Width;
            cursor = btnMarkAllRead.Left - 10;

            if (btnRefreshNotif != null)
            {
                btnRefreshNotif.Left = cursor - btnRefreshNotif.Width;
            }

            if (pbAsyncNotif != null && lblAsyncStatus != null)
            {
                pbAsyncNotif.Visible = showProgressUi;
                lblAsyncStatus.Visible = showProgressUi;

                if (showProgressUi)
                {
                    lblAsyncStatus.Location = new Point(rightEdge - lblAsyncStatus.Width, 78);
                    pbAsyncNotif.Location = new Point(lblAsyncStatus.Left - pbAsyncNotif.Width - 10, 81);
                }
            }
        }

        private void AdjustCardsWidth(bool showProgressUi = false)
        {
            int containerWidth = (this.Parent != null) ? this.Parent.ClientSize.Width : this.ClientSize.Width;
            int leftMargin = 24;
            int rightMargin = 28;
            int targetWidth = containerWidth - leftMargin - rightMargin;

            if (targetWidth < 500) return;

            flpNotifications.Left = leftMargin;
            flpNotifications.Width = targetWidth;
            flpNotifications.Height = this.ClientSize.Height - flpNotifications.Top - 20;

            LayoutHeaderActions(leftMargin + targetWidth, showProgressUi);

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

        private void UpdateStatusSafely(int percentage, string message, Color? color = null)
        {
            if (this.IsDisposed || !this.IsHandleCreated) return;

            if (this.InvokeRequired)
            {
                this.Invoke(new Action(() => UpdateStatusSafely(percentage, message, color)));
                return;
            }

            pbAsyncNotif.Value = Math.Min(100, Math.Max(0, percentage));
            lblAsyncStatus.Text = message;
            if (color.HasValue)
                lblAsyncStatus.ForeColor = color.Value;
        }

        private void SetLoadingUiState(bool loading, bool showProgressUi)
        {
            _isLoadingNotifications = loading;
            btnRefreshNotif.Enabled = !loading;
            btnMarkAllRead.Enabled = !loading;
            btnClearAll.Enabled = !loading;
            AdjustCardsWidth(loading && showProgressUi);
        }

        private void WireUpButtons()
        {
            btnFilterAll.Click += async (s, e) => await LoadNotificationsAsync("All", showProgressUi: false, cancelPrevious: true);
            btnFilterUnread.Click += async (s, e) => await LoadNotificationsAsync("Unread", showProgressUi: false, cancelPrevious: true);
            btnFilterAssigned.Click += async (s, e) => await LoadNotificationsAsync("Assigned", showProgressUi: false, cancelPrevious: true);
            btnFilterCompleted.Click += async (s, e) => await LoadNotificationsAsync("Completed", showProgressUi: false, cancelPrevious: true);
            btnFilterDeadlines.Click += async (s, e) => await LoadNotificationsAsync("Deadline", showProgressUi: false, cancelPrevious: true);
            btnFilterProjects.Click += async (s, e) => await LoadNotificationsAsync("Project", showProgressUi: false, cancelPrevious: true);

            btnMarkAllRead.Click += btnMarkAllRead_Click;
            btnClearAll.Click += btnClearAll_Click;
        }

        private async Task LoadNotificationsAsync(string filter, bool showProgressUi, bool cancelPrevious)
        {
            if (_isLoadingNotifications && !cancelPrevious) return;

            if (cancelPrevious)
            {
                _loadCts?.Cancel();
            }

            _loadCts?.Dispose();
            _loadCts = new CancellationTokenSource();
            CancellationToken token = _loadCts.Token;

            currentFilter = filter;
            HighlightActiveFilterButton(filter);

            SetLoadingUiState(true, showProgressUi);
            if (showProgressUi)
                UpdateStatusSafely(20, "Refreshing (20%)...", Color.FromArgb(37, 99, 235));

            IProgress<NotifProgressInfo> progress = new Progress<NotifProgressInfo>(info =>
            {
                if (showProgressUi)
                    UpdateStatusSafely(info.Percentage, info.Message, Color.FromArgb(37, 99, 235));
            });

            try
            {
                int unreadCount = await Task.Run(
                    () => FetchNotificationsWorker(filter, progress, token, simulateSteps: showProgressUi),
                    token);

                if (token.IsCancellationRequested || this.IsDisposed) return;

                lblUnreadCount.Text = unreadCount + " unread";

                List<NotificationItem> snapshot;
                lock (_syncLock)
                {
                    snapshot = _cachedNotifications.ToList();
                }

                RenderNotificationCards(snapshot);

                if (Application.OpenForms["MainBarForm"] is MainBarForm mainBar)
                {
                    mainBar.UpdateNotificationBadge();
                }

                if (showProgressUi)
                {
                    UpdateStatusSafely(100, "Updated (100%)", Color.FromArgb(22, 163, 74));
                    await Task.Delay(400);
                }
            }
            catch (OperationCanceledException)
            {
                if (showProgressUi)
                    MessageBox.Show("Notifications refresh was cancelled.", "Cancelled", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            catch (SqlException ex)
            {
                MessageBox.Show("Error loading notifications: " + ex.Message, "Database Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                if (!token.IsCancellationRequested)
                    SetLoadingUiState(false, false);
            }
        }

        private int FetchNotificationsWorker(string filter, IProgress<NotifProgressInfo> progress, CancellationToken token, bool simulateSteps)
        {
            token.ThrowIfCancellationRequested();
            int unread = 0;
            var fetched = new List<NotificationItem>();

            progress?.Report(new NotifProgressInfo { Percentage = 50, Message = "Loading items (50%)..." });
            if (simulateSteps) Thread.Sleep(200);
            token.ThrowIfCancellationRequested();

            using (SqlConnection conn = DbHelper.GetConnection())
            {
                conn.Open();

                string countQuery = "SELECT COUNT(*) FROM Notifications WHERE UserID = @UserID AND IsRead = 0";
                using (SqlCommand countCmd = new SqlCommand(countQuery, conn))
                {
                    countCmd.Parameters.AddWithValue("@UserID", DbHelper.CurrentUserID);
                    unread = Convert.ToInt32(countCmd.ExecuteScalar());
                }

                token.ThrowIfCancellationRequested();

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
                            token.ThrowIfCancellationRequested();
                            fetched.Add(new NotificationItem
                            {
                                NotificationID = Convert.ToInt32(reader["NotificationID"]),
                                Title = reader["Title"].ToString(),
                                Details = reader["Details"].ToString(),
                                Category = reader["Category"].ToString(),
                                IsRead = Convert.ToBoolean(reader["IsRead"]),
                                CreatedAt = Convert.ToDateTime(reader["CreatedAt"])
                            });
                        }
                    }
                }
            }

            progress?.Report(new NotifProgressInfo { Percentage = 85, Message = "Rendering list (85%)..." });
            if (simulateSteps) Thread.Sleep(150);
            token.ThrowIfCancellationRequested();

            lock (_syncLock)
            {
                _cachedNotifications.Clear();
                _cachedNotifications.AddRange(fetched);
            }

            return unread;
        }

        private void RenderNotificationCards(List<NotificationItem> items)
        {
            flpNotifications.SuspendLayout();
            flpNotifications.Controls.Clear();

            foreach (var n in items)
            {
                Panel card = CreateNotificationCard(n.NotificationID, n.Title, n.Details, n.Category, n.IsRead, n.CreatedAt);
                flpNotifications.Controls.Add(card);
            }

            flpNotifications.ResumeLayout();
            AdjustCardsWidth(_isLoadingNotifications && pbAsyncNotif.Visible);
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

        private async Task MarkSingleAsReadAsync(int notifId)
        {
            try
            {
                await Task.Run(() =>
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
                });

                await LoadNotificationsAsync(currentFilter, showProgressUi: false, cancelPrevious: true);
            }
            catch (SqlException ex)
            {
                MessageBox.Show("Error updating notification: " + ex.Message, "Database Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private async Task DeleteSingleNotificationAsync(int notifId)
        {
            try
            {
                await Task.Run(() =>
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
                });

                await LoadNotificationsAsync(currentFilter, showProgressUi: false, cancelPrevious: true);
            }
            catch (SqlException ex)
            {
                MessageBox.Show("Error deleting notification: " + ex.Message, "Database Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private async void btnMarkAllRead_Click(object sender, EventArgs e)
        {
            btnMarkAllRead.Enabled = false;
            try
            {
                await Task.Run(() =>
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
                });

                await LoadNotificationsAsync(currentFilter, showProgressUi: false, cancelPrevious: true);
            }
            catch (SqlException ex)
            {
                MessageBox.Show("Error: " + ex.Message, "Database Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                btnMarkAllRead.Enabled = true;
            }
        }

        private async void btnClearAll_Click(object sender, EventArgs e)
        {
            DialogResult confirm = MessageBox.Show("Are you sure you want to clear all notifications?", "Confirm Clear", MessageBoxButtons.YesNo, MessageBoxIcon.Warning);
            if (confirm != DialogResult.Yes) return;

            btnClearAll.Enabled = false;
            try
            {
                await Task.Run(() =>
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
                });

                await LoadNotificationsAsync(currentFilter, showProgressUi: false, cancelPrevious: true);
            }
            catch (SqlException ex)
            {
                MessageBox.Show("Error: " + ex.Message, "Database Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                btnClearAll.Enabled = true;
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
                lblCardRead.Click += async (s, e) => await MarkSingleAsReadAsync(notifId);
                card.Controls.Add(lblCardRead);
            }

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
            lblCardDismiss.Click += async (s, e) => await DeleteSingleNotificationAsync(notifId);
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
            FixResponsiveLayout(_isLoadingNotifications && pbAsyncNotif.Visible);
            AdjustCardsWidth(_isLoadingNotifications && pbAsyncNotif.Visible);
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            _loadCts?.Cancel();
            _loadCts?.Dispose();
            base.OnFormClosing(e);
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