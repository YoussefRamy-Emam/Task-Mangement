using Microsoft.Data.SqlClient;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Task_Mangement
{
    public partial class Dashboard : Form
    {
        private readonly float[] colWidths = { 21f, 13f, 9f, 11f, 13f, 10f, 23f };

        private readonly object _syncLock = new object();
        private readonly List<DashboardTaskRow> _cachedTasks = new List<DashboardTaskRow>();

        private static bool? _hasRoleColumnCache;
        private int _lastLayoutWidth = -1;

        private CancellationTokenSource _loadCts;
        private CancellationTokenSource _liveWatcherCts;
        private System.Windows.Forms.Timer _bannerHideTimer;
        private int _lastSeenNotificationId = -1;
        private bool _isInitializing = true;

        private ProgressBar pbDashboardAsync;
        private Label lblDashboardAsyncStatus;

        private class DashboardTaskRow
        {
            public int TaskID { get; set; }
            public int? ProjectID { get; set; }
            public bool CanManage { get; set; }
            public string Title { get; set; }
            public string ProjectName { get; set; }
            public string Priority { get; set; }
            public string Status { get; set; }
            public string AssignedName { get; set; }
            public DateTime? RawDeadline { get; set; }
            public string DueDate { get; set; }
        }

        private class LiveNotificationItem
        {
            public int NotificationID { get; set; }
            public string Title { get; set; }
            public string Details { get; set; }
            public DateTime CreatedAt { get; set; }
        }

        private class DashboardPayload
        {
            public List<string> UserProjects { get; set; } = new List<string>();
            public int LatestNotifId { get; set; }
            public int Total { get; set; }
            public int InProg { get; set; }
            public int DoneCount { get; set; }
            public int OverdueCount { get; set; }
            public List<DashboardTaskRow> Tasks { get; set; } = new List<DashboardTaskRow>();
        }

        public Dashboard()
        {
            InitializeComponent();
            SetupAsyncStatusIndicator();
            SetupLiveNotificationBanner();

            plnMainDashboard.Dock = DockStyle.Fill;
            plnMainDashboard.Resize += (s, e) => FixResponsiveLayout();
            lblDate.Text = DateTime.Now.ToString("dddd, MMM d yyyy");
            InitializeFilterDefaults();
            WireFilterEvents();
            FixResponsiveLayout();

            _ = InitializeDashboardAndLiveWatcherAsync();
        }

        private async Task InitializeDashboardAndLiveWatcherAsync()
        {
            await LoadDashboardDataAsync(includeProjectsList: true);
            StartLiveNotificationWatcher();
        }

        private void SetupLiveNotificationBanner()
        {
            // إخفاء الشريط الأخضر افتراضياً؛ لا يظهر إلا عند وصول تعديل/إشعار جديد أثناء فتح الشاشة
            panel6.Visible = false;

            _bannerHideTimer = new System.Windows.Forms.Timer
            {
                Interval = 30000 // 30 ثانية ثم يختفي تلقائياً
            };
            _bannerHideTimer.Tick += (s, e) =>
            {
                _bannerHideTimer.Stop();
                if (!panel6.IsDisposed)
                {
                    panel6.Visible = false;
                }
            };

            // استقبال الرسائل القادمة من السيرفر عبر TCP وتحديث الواجهة بأمان (Thread-Safe)
            EventHandler<NetworkPacketEventArgs> tcpHandler = (s, pkt) =>
            {
                if (plnMainDashboard == null || plnMainDashboard.IsDisposed || !plnMainDashboard.IsHandleCreated) return;

                plnMainDashboard.BeginInvoke(new Action(async () =>
                {
                    if (plnMainDashboard.IsDisposed) return;

                    ShowLiveNotificationBanner($"{pkt.SenderName}: {pkt.Title}", pkt.Details, pkt.ReceivedAt);
                    await LoadDashboardDataAsync(includeProjectsList: false);

                    if (plnMainDashboard.FindForm() is MainBarForm mainBar)
                    {
                        await mainBar.UpdateNotificationBadgeAsync();
                    }
                }));
            };

            NetworkClientManager.MessageReceived += tcpHandler;

            plnMainDashboard.Disposed += (s, e) =>
            {
                NetworkClientManager.MessageReceived -= tcpHandler;
                _liveWatcherCts?.Cancel();
                _liveWatcherCts?.Dispose();
                _bannerHideTimer?.Stop();
                _bannerHideTimer?.Dispose();
            };
        }

        /// <summary>
        /// استدعاء هذه الدالة (سواء من الشبكة TCP Socket أو من مراقب الخلفية)
        /// يُظهر الشريط الأخضر بنص الإشعار الفعلي لمدة 30 ثانية ثم يخفيه تلقائياً
        /// </summary>
        public void ShowLiveNotificationBanner(string title, string details, DateTime? createdAt = null)
        {
            if (plnMainDashboard == null || plnMainDashboard.IsDisposed || !plnMainDashboard.IsHandleCreated) return;

            if (plnMainDashboard.InvokeRequired)
            {
                plnMainDashboard.Invoke(new Action(() => ShowLiveNotificationBanner(title, details, createdAt)));
                return;
            }

            string cleanTitle = title?.Trim() ?? "Notification";
            string cleanDetails = details?.Trim() ?? "";

            lblMessageNotif.Text = string.IsNullOrEmpty(cleanDetails)
                ? $"●  {cleanTitle}"
                : $"●  {cleanTitle} - {cleanDetails}";

            panel6.Location = new Point(16, 95);
            panel6.Width = plnMainDashboard.ClientSize.Width - 32;

            DateTime dt = createdAt ?? DateTime.Now;
            lblTimeNotif.Text = dt.ToString("MMM dd, hh:mm tt");
            lblTimeNotif.Left = panel6.Width - lblTimeNotif.Width - 15;

            panel6.Visible = true;
            panel6.BringToFront();

            // إعادة ضبط مؤقت الـ 30 ثانية من البداية
            _bannerHideTimer.Stop();
            _bannerHideTimer.Start();
        }

        private void StartLiveNotificationWatcher()
        {
            _liveWatcherCts?.Cancel();
            _liveWatcherCts?.Dispose();
            _liveWatcherCts = new CancellationTokenSource();
            CancellationToken token = _liveWatcherCts.Token;

            _ = Task.Run(async () =>
            {
                while (!token.IsCancellationRequested)
                {
                    try
                    {
                        await Task.Delay(3000, token); // فحص خفيف كل 3 ثوانٍ في الخلفية
                        if (token.IsCancellationRequested || plnMainDashboard.IsDisposed) break;

                        LiveNotificationItem newNotif = FetchLatestNotificationIfNewer(_lastSeenNotificationId);
                        if (newNotif != null && !token.IsCancellationRequested && !plnMainDashboard.IsDisposed)
                        {
                            _lastSeenNotificationId = newNotif.NotificationID;

                            if (plnMainDashboard.IsHandleCreated)
                            {
                                plnMainDashboard.BeginInvoke(new Action(async () =>
                                {
                                    if (plnMainDashboard.IsDisposed) return;

                                    // 1. إظهار الإشعار الأخضر لمدة 30 ثانية
                                    ShowLiveNotificationBanner(newNotif.Title, newNotif.Details, newNotif.CreatedAt);

                                    // 2. تحديث بيانات الجدول والإحصائيات لحظياً دون إعادة تحميل المشاريع
                                    await LoadDashboardDataAsync(includeProjectsList: false);

                                    // 3. تحديث شارة الإشعارات الحمراء في الشريط الجانبي إن وجدت
                                    if (plnMainDashboard.FindForm() is MainBarForm mainBar)
                                    {
                                        await mainBar.UpdateNotificationBadgeAsync();
                                    }
                                }));
                            }
                        }
                    }
                    catch (OperationCanceledException)
                    {
                        break;
                    }
                    catch
                    {
                        // تجاهل أي انقطاع لحظي للشبكة والاستمرار في المراقبة
                    }
                }
            }, token);
        }

        private LiveNotificationItem FetchLatestNotificationIfNewer(int currentLastId)
        {
            if (DbHelper.CurrentUserID <= 0) return null;

            using (SqlConnection conn = DbHelper.GetConnection())
            {
                string sql = @"SELECT TOP 1 NotificationID, Title, Details, CreatedAt
                               FROM Notifications WITH (NOLOCK)
                               WHERE UserID = @UserID AND NotificationID > @LastID
                               ORDER BY NotificationID DESC";

                using (SqlCommand cmd = new SqlCommand(sql, conn))
                {
                    cmd.Parameters.AddWithValue("@UserID", DbHelper.CurrentUserID);
                    cmd.Parameters.AddWithValue("@LastID", currentLastId);
                    conn.Open();

                    using (SqlDataReader r = cmd.ExecuteReader())
                    {
                        if (r.Read())
                        {
                            return new LiveNotificationItem
                            {
                                NotificationID = Convert.ToInt32(r["NotificationID"]),
                                Title = r["Title"]?.ToString() ?? "",
                                Details = r["Details"]?.ToString() ?? "",
                                CreatedAt = r["CreatedAt"] != DBNull.Value ? Convert.ToDateTime(r["CreatedAt"]) : DateTime.Now
                            };
                        }
                    }
                }
            }
            return null;
        }

        private void Dashboard_Load(object sender, EventArgs e)
        {
            if (!this.TopLevel)
            {
                plnMainDashboard.Dock = DockStyle.Fill;
            }
            FixResponsiveLayout();
        }

        private void SetupAsyncStatusIndicator()
        {
            pbDashboardAsync = new ProgressBar
            {
                Location = new Point(220, 70),
                Size = new Size(120, 10),
                Minimum = 0,
                Maximum = 100,
                Value = 0,
                Visible = false
            };

            lblDashboardAsyncStatus = new Label
            {
                Text = "Ready",
                Location = new Point(348, 66),
                AutoSize = true,
                Font = new Font("Segoe UI Semibold", 8.8F, FontStyle.Bold),
                ForeColor = Color.FromArgb(107, 114, 128),
                Visible = false
            };

            plnMainDashboard.Controls.Add(pbDashboardAsync);
            plnMainDashboard.Controls.Add(lblDashboardAsyncStatus);
        }

        private void SetAsyncIndicatorSafely(int progressVal, string statusText, bool visible)
        {
            if (plnMainDashboard == null || plnMainDashboard.IsDisposed || !plnMainDashboard.IsHandleCreated) return;

            if (plnMainDashboard.InvokeRequired)
            {
                plnMainDashboard.Invoke(new Action(() => SetAsyncIndicatorSafely(progressVal, statusText, visible)));
                return;
            }

            pbDashboardAsync.Visible = visible;
            pbDashboardAsync.Value = Math.Min(100, Math.Max(0, progressVal));
            lblDashboardAsyncStatus.Visible = visible;
            lblDashboardAsyncStatus.Text = statusText;
        }

        private void FixResponsiveLayout()
        {
            int margin = 16;
            int w = plnMainDashboard.ClientSize.Width - (margin * 2);
            if (w <= 0 || w == _lastLayoutWidth) return;
            _lastLayoutWidth = w;

            plnMainDashboard.SuspendLayout();
            plnMainDashboard.AutoScroll = true;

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
            tableLayoutPanel3.MinimumSize = Size.Empty;
            tableLayoutPanel3.MaximumSize = Size.Empty;

            ApplyUniformColumns(tableLayoutPanel2);
            ApplyUniformColumns(tableLayoutPanel3);
            if (tableLayoutPanel2.Controls.Count != 7 || tableLayoutPanel2.Controls[0].Text != "Title")
                BuildDynamicTableHeader();

            plnMainDashboard.ResumeLayout(false);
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

        private void InitializeFilterDefaults()
        {
            _isInitializing = true;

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
            cmbProject.SelectedIndex = 0;

            _isInitializing = false;
        }

        private void WireFilterEvents()
        {
            textBoxSearch.TextChanged += (s, e) =>
            {
                if (_isInitializing) return;
                ApplyCachedFiltersToTable();
            };
            cmbPriority.SelectedIndexChanged += (s, e) =>
            {
                if (_isInitializing) return;
                ApplyCachedFiltersToTable();
            };
            cmbStatus.SelectedIndexChanged += (s, e) =>
            {
                if (_isInitializing) return;
                ApplyCachedFiltersToTable();
            };
            cmbProject.SelectedIndexChanged += (s, e) =>
            {
                if (_isInitializing) return;
                ApplyCachedFiltersToTable();
            };
            cmbDeadline.SelectedIndexChanged += (s, e) =>
            {
                if (_isInitializing) return;
                ApplyCachedFiltersToTable();
            };
        }

        public async void LoadDashboardData()
        {
            await LoadDashboardDataAsync(includeProjectsList: true);
        }

        public async Task LoadDashboardDataAsync(bool includeProjectsList = false)
        {
            _loadCts?.Cancel();
            _loadCts?.Dispose();
            _loadCts = new CancellationTokenSource();
            CancellationToken token = _loadCts.Token;

            SetAsyncIndicatorSafely(35, "Loading...", true);

            try
            {
                DashboardPayload payload = await Task.Run(() =>
                    FetchAllDashboardBatchWorker(includeProjectsList, token),
                    token);

                if (token.IsCancellationRequested || this.IsDisposed || plnMainDashboard.IsDisposed) return;

                // تسجيل أحدث NotificationID عند التحميل الأولي حتى لا يُعرض القديم كأنه لحظي
                if (_lastSeenNotificationId < 0)
                {
                    _lastSeenNotificationId = payload.LatestNotifId;
                }

                plnMainDashboard.SuspendLayout();

                if (includeProjectsList && payload.UserProjects.Count > 0)
                {
                    _isInitializing = true;
                    string currentSelection = cmbProject.SelectedItem?.ToString() ?? "All";
                    foreach (string p in payload.UserProjects)
                    {
                        if (!cmbProject.Items.Contains(p))
                            cmbProject.Items.Add(p);
                    }
                    if (cmbProject.Items.Contains(currentSelection))
                        cmbProject.SelectedItem = currentSelection;
                    _isInitializing = false;
                }

                label3.Text = payload.Total.ToString();
                lblNumProgress.Text = payload.InProg.ToString();
                lblNumDone.Text = payload.DoneCount.ToString();
                label6.Text = payload.OverdueCount.ToString();

                int percent = payload.Total > 0 ? (int)Math.Round((double)payload.DoneCount / payload.Total * 100) : 0;
                label8.Text = percent + "%";
                pbCompletion.Value = Math.Min(100, Math.Max(0, percent));

                ApplyCachedFiltersToTable();
                plnMainDashboard.ResumeLayout(true);

                SetAsyncIndicatorSafely(100, "Ready", false);
            }
            catch (OperationCanceledException) { }
            catch (SqlException ex)
            {
                SetAsyncIndicatorSafely(0, "DB Error", false);
                MessageBox.Show("Database Error: " + ex.Message, "SQL Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            catch (Exception ex)
            {
                SetAsyncIndicatorSafely(0, "Error", false);
                MessageBox.Show("Error loading dashboard: " + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private DashboardPayload FetchAllDashboardBatchWorker(
            bool includeProjectsList,
            CancellationToken token)
        {
            token.ThrowIfCancellationRequested();
            var result = new DashboardPayload();

            using (SqlConnection conn = DbHelper.GetConnection())
            {
                conn.Open();

                if (!_hasRoleColumnCache.HasValue)
                {
                    using (SqlCommand colCmd = new SqlCommand("SELECT COL_LENGTH('ProjectMembers', 'Role')", conn))
                    {
                        object colLen = colCmd.ExecuteScalar();
                        _hasRoleColumnCache = colLen != null && colLen != DBNull.Value;
                    }
                }

                string pmJoin = _hasRoleColumnCache.Value
                    ? "LEFT JOIN ProjectMembers PM ON PM.ProjectID = T.ProjectID AND PM.UserID = @UserID"
                    : "";

                string adminCheckExpr = _hasRoleColumnCache.Value
                    ? "CASE WHEN T.ProjectID IS NULL OR P.OwnerID = @UserID OR LOWER(ISNULL(PM.Role, '')) = 'admin' THEN 1 ELSE 0 END"
                    : "CASE WHEN T.ProjectID IS NULL OR P.OwnerID = @UserID THEN 1 ELSE 0 END";

                string batchSql = $@"
                    SELECT ISNULL(MAX(NotificationID), 0) AS MaxNotifID
                    FROM Notifications WITH (NOLOCK)
                    WHERE UserID = @UserID;

                    SELECT 
                        COUNT(*) AS Total,
                        SUM(CASE WHEN LOWER(Status) = 'in progress' THEN 1 ELSE 0 END) AS InProg,
                        SUM(CASE WHEN LOWER(Status) = 'done' THEN 1 ELSE 0 END) AS DoneCount,
                        SUM(CASE WHEN LOWER(Status) <> 'done' AND Deadline < CAST(GETDATE() AS DATE) THEN 1 ELSE 0 END) AS OverdueCount
                    FROM Tasks WITH (NOLOCK)
                    WHERE AssignedTo = @UserID;

                    SELECT T.TaskID, T.Title, T.ProjectID,
                           ({adminCheckExpr}) AS CanManage,
                           ISNULL(P.ProjectName, 'None(Personal)') AS ProjectName,
                           T.Priority, T.Status, ISNULL(U.FullName, 'Unassigned') AS AssignedName, T.Deadline
                    FROM Tasks T WITH (NOLOCK)
                    LEFT JOIN Projects P WITH (NOLOCK) ON T.ProjectID = P.ProjectID
                    LEFT JOIN Users U WITH (NOLOCK) ON T.AssignedTo = U.UserID
                    {pmJoin}
                    WHERE T.AssignedTo = @UserID
                    ORDER BY T.Deadline ASC;";

                if (includeProjectsList)
                {
                    batchSql += @"
                    SELECT P.ProjectName FROM Projects P WITH (NOLOCK) WHERE P.OwnerID = @UserID
                    UNION
                    SELECT P.ProjectName FROM Projects P WITH (NOLOCK) INNER JOIN ProjectMembers PM2 WITH (NOLOCK) ON P.ProjectID = PM2.ProjectID WHERE PM2.UserID = @UserID;";
                }

                using (SqlCommand cmd = new SqlCommand(batchSql, conn))
                {
                    cmd.Parameters.AddWithValue("@UserID", DbHelper.CurrentUserID);

                    using (SqlDataReader r = cmd.ExecuteReader())
                    {
                        if (r.Read())
                        {
                            result.LatestNotifId = r["MaxNotifID"] != DBNull.Value ? Convert.ToInt32(r["MaxNotifID"]) : 0;
                        }

                        if (r.NextResult() && r.Read())
                        {
                            result.Total = r["Total"] != DBNull.Value ? Convert.ToInt32(r["Total"]) : 0;
                            result.InProg = r["InProg"] != DBNull.Value ? Convert.ToInt32(r["InProg"]) : 0;
                            result.DoneCount = r["DoneCount"] != DBNull.Value ? Convert.ToInt32(r["DoneCount"]) : 0;
                            result.OverdueCount = r["OverdueCount"] != DBNull.Value ? Convert.ToInt32(r["OverdueCount"]) : 0;
                        }

                        if (r.NextResult())
                        {
                            while (r.Read())
                            {
                                token.ThrowIfCancellationRequested();
                                DateTime? rawDate = r["Deadline"] != DBNull.Value ? (DateTime?)Convert.ToDateTime(r["Deadline"]) : null;
                                result.Tasks.Add(new DashboardTaskRow
                                {
                                    TaskID = Convert.ToInt32(r["TaskID"]),
                                    ProjectID = r["ProjectID"] != DBNull.Value ? (int?)Convert.ToInt32(r["ProjectID"]) : null,
                                    CanManage = Convert.ToInt32(r["CanManage"]) == 1,
                                    Title = r["Title"].ToString(),
                                    ProjectName = r["ProjectName"].ToString(),
                                    Priority = r["Priority"].ToString(),
                                    Status = r["Status"].ToString(),
                                    AssignedName = r["AssignedName"].ToString(),
                                    RawDeadline = rawDate,
                                    DueDate = rawDate.HasValue ? rawDate.Value.ToString("MMM dd") : "No date"
                                });
                            }
                        }

                        if (includeProjectsList && r.NextResult())
                        {
                            while (r.Read())
                                result.UserProjects.Add(r["ProjectName"].ToString());
                        }
                    }
                }
            }

            lock (_syncLock)
            {
                _cachedTasks.Clear();
                _cachedTasks.AddRange(result.Tasks);
            }

            return result;
        }

        private void ApplyCachedFiltersToTable()
        {
            string search = textBoxSearch.Text.Trim();
            string selectedPriority = cmbPriority.SelectedItem?.ToString() ?? "All";
            string selectedStatus = cmbStatus.SelectedItem?.ToString() ?? "All";
            string selectedProject = cmbProject.SelectedItem?.ToString() ?? "All";
            string selectedDeadline = cmbDeadline.SelectedItem?.ToString() ?? "All";
            DateTime today = DateTime.Today;

            List<DashboardTaskRow> filtered;
            lock (_syncLock)
            {
                IEnumerable<DashboardTaskRow> query = _cachedTasks;

                if (!string.IsNullOrEmpty(search) && search != "Search by title")
                    query = query.Where(t => t.Title != null && t.Title.IndexOf(search, StringComparison.OrdinalIgnoreCase) >= 0);

                if (selectedPriority != "All")
                    query = query.Where(t => string.Equals(t.Priority, selectedPriority, StringComparison.OrdinalIgnoreCase));

                if (selectedStatus != "All")
                    query = query.Where(t => string.Equals(t.Status, selectedStatus, StringComparison.OrdinalIgnoreCase));

                if (selectedProject != "All")
                {
                    if (selectedProject == "None(Personal)")
                        query = query.Where(t => !t.ProjectID.HasValue);
                    else
                        query = query.Where(t => string.Equals(t.ProjectName, selectedProject, StringComparison.OrdinalIgnoreCase));
                }

                if (selectedDeadline != "All")
                {
                    if (selectedDeadline == "Overdue")
                        query = query.Where(t => !string.Equals(t.Status, "Done", StringComparison.OrdinalIgnoreCase) && t.RawDeadline.HasValue && t.RawDeadline.Value.Date < today);
                    else if (selectedDeadline == "Today")
                        query = query.Where(t => t.RawDeadline.HasValue && t.RawDeadline.Value.Date == today);
                    else if (selectedDeadline == "Upcoming")
                        query = query.Where(t => t.RawDeadline.HasValue && t.RawDeadline.Value.Date > today);
                }

                filtered = query.ToList();
            }

            RenderTasksTable(filtered);
        }

        private void RenderTasksTable(List<DashboardTaskRow> rows)
        {
            int currentWidth = tableLayoutPanel2.Width > 0 ? tableLayoutPanel2.Width : (plnMainDashboard.ClientSize.Width - 32);

            tableLayoutPanel3.Visible = false;
            tableLayoutPanel3.Controls.Clear();
            tableLayoutPanel3.RowStyles.Clear();
            tableLayoutPanel3.AutoSize = false;
            tableLayoutPanel3.Width = currentWidth;
            tableLayoutPanel3.Height = rows.Count * 46;
            tableLayoutPanel3.RowCount = Math.Max(1, rows.Count);
            tableLayoutPanel3.CellBorderStyle = TableLayoutPanelCellBorderStyle.Single;
            ApplyUniformColumns(tableLayoutPanel3);

            for (int i = 0; i < rows.Count; i++)
            {
                var item = rows[i];
                AddTaskRow(i, item.TaskID, item.ProjectID, item.CanManage, item.Title, item.ProjectName, item.Priority, item.Status, item.AssignedName, item.DueDate);
            }

            tableLayoutPanel3.Visible = true;
            tableLayoutPanel3.PerformLayout();
        }

        private void AddTaskRow(int row, int taskId, int? projectId, bool isAdminOrOwner, string title, string project, string priority, string status, string assigned, string dueDate)
        {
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

            if (status.Equals("To Do", StringComparison.OrdinalIgnoreCase))
            {
                Button btnInProgress = new Button
                {
                    Text = "In Progress",
                    Size = new Size(82, 26),
                    BackColor = Color.FromArgb(219, 234, 254),
                    ForeColor = Color.FromArgb(30, 64, 175),
                    FlatStyle = FlatStyle.Flat,
                    Font = new Font("Segoe UI", 7.8F, FontStyle.Bold),
                    Margin = new Padding(0, 0, 4, 0),
                    Cursor = Cursors.Hand
                };
                btnInProgress.FlatAppearance.BorderColor = Color.FromArgb(147, 197, 253);
                btnInProgress.Click += async (s, e) => await AdvanceTaskStatusAsync(taskId, title, "In Progress");
                actionPanel.Controls.Add(btnInProgress);
            }
            else if (status.Equals("In Progress", StringComparison.OrdinalIgnoreCase))
            {
                Button btnRowDone = new Button
                {
                    Text = "✓ Done",
                    Size = new Size(64, 26),
                    BackColor = Color.FromArgb(220, 252, 231),
                    ForeColor = Color.FromArgb(22, 101, 52),
                    FlatStyle = FlatStyle.Flat,
                    Font = new Font("Segoe UI", 8F, FontStyle.Bold),
                    Margin = new Padding(0, 0, 4, 0),
                    Cursor = Cursors.Hand
                };
                btnRowDone.FlatAppearance.BorderColor = Color.FromArgb(134, 239, 172);
                btnRowDone.Click += async (s, e) => await AdvanceTaskStatusAsync(taskId, title, "Done");
                actionPanel.Controls.Add(btnRowDone);
            }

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
            btnRowEdit.Click += async (s, e) => await EditTaskAsync(taskId, isProjectTask, isAdminOrOwner);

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
            btnRowDelete.Click += async (s, e) => await DeleteTaskAsync(taskId, title, isProjectTask, isAdminOrOwner);

            actionPanel.Controls.Add(btnRowEdit);
            actionPanel.Controls.Add(btnRowDelete);
            tableLayoutPanel3.Controls.Add(actionPanel, 6, row);
        }

        private async Task AdvanceTaskStatusAsync(int taskId, string title, string newStatus)
        {
            SetAsyncIndicatorSafely(30, "Updating...", true);
            try
            {
                await Task.Run(() =>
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
                });

                await NetworkClientManager.SendEventAsync(
                    newStatus.Equals("Done", StringComparison.OrdinalIgnoreCase) ? "TASK_COMPLETED" : "TASK_UPDATED",
                    0,
                    $"Task {newStatus}",
                    $"\"{title}\" is now {newStatus}"
                );

                await LoadDashboardDataAsync(includeProjectsList: false);
            }
            catch (SqlException ex)
            {
                SetAsyncIndicatorSafely(0, "Error", false);
                MessageBox.Show("Error updating task status: " + ex.Message, "Database Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private async Task EditTaskAsync(int taskId, bool isProjectTask, bool isAdminOrOwner)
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

            await LoadDashboardDataAsync(includeProjectsList: false);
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

        private async Task DeleteTaskAsync(int taskId, string title, bool isProjectTask, bool isAdminOrOwner)
        {
            if (isProjectTask && !isAdminOrOwner)
            {
                MessageBox.Show("Only the project Admin/Owner can delete project tasks.", "Access Denied", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (MessageBox.Show($"Delete task \"{title}\"?", "Confirm Delete", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes)
                return;

            SetAsyncIndicatorSafely(30, "Deleting...", true);
            try
            {
                await Task.Run(() =>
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
                });

                await LoadDashboardDataAsync(includeProjectsList: false);
            }
            catch (SqlException ex)
            {
                SetAsyncIndicatorSafely(0, "Error", false);
                MessageBox.Show("Error deleting task: " + ex.Message, "Database Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void btnNewTask_Click(object sender, EventArgs e)
        {
            contextMenuStrip1.Show(btnNewTask, new Point(0, btnNewTask.Height));
        }

        private async void newPersonalTaskToolStripMenuItem_Click(object sender, EventArgs e)
        {
            NewTask newTask = new NewTask();
            newTask.ShowDialog();
            await LoadDashboardDataAsync(includeProjectsList: false);
        }

        private async void newProjectTaskToolStripMenuItem_Click(object sender, EventArgs e)
        {
            New_Project_Task newTask = new New_Project_Task();
            newTask.ShowDialog();
            await LoadDashboardDataAsync(includeProjectsList: false);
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

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            _loadCts?.Cancel();
            _loadCts?.Dispose();
            _liveWatcherCts?.Cancel();
            _liveWatcherCts?.Dispose();
            if (_bannerHideTimer != null)
            {
                _bannerHideTimer.Stop();
                _bannerHideTimer.Dispose();
            }
            base.OnFormClosing(e);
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