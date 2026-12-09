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
    public partial class WorkFlow : Form
    {
        private bool hasRoleColumn = true;
        private bool isLoadingFilters = false;
        private readonly HashSet<int> managedProjectIds = new HashSet<int>();
        private readonly List<BoardTaskItem> _boardTasks = new List<BoardTaskItem>();
        private readonly object _syncLock = new object();

        private CancellationTokenSource _loadCts;
        private bool _isLoadingBoard = false;
        private EventHandler<NetworkPacketEventArgs> _workflowTcpHandler;

        private Button btnCancelBoard;
        private ProgressBar pbAsyncBoard;
        private Label lblAsyncStatus;

        private class FilterOption
        {
            public string Mode { get; set; } // "ALL", "PERSONAL", "PROJECT"
            public int ProjectID { get; set; }
            public string DisplayName { get; set; }
            public bool IsManager { get; set; }
            public override string ToString() => DisplayName;
        }

        private class BoardTaskItem
        {
            public int TaskID { get; set; }
            public string Title { get; set; }
            public string Status { get; set; }
            public string Priority { get; set; }
            public DateTime Deadline { get; set; }
            public int? ProjectID { get; set; }
            public string ProjectName { get; set; }
            public int AssignedTo { get; set; }
            public string AssigneeName { get; set; }
        }

        private class BoardProgressInfo
        {
            public int Percentage { get; set; }
            public string Message { get; set; }
        }

        public WorkFlow()
        {
            InitializeComponent();
            SetupBoardUI();
            SetupMultithreadingControls();
            SetupRealtimeNetworkSync();
            LayoutBoardColumns(showProgressUi: false);
            plnWorkFlow.Resize += (s, e) => LayoutBoardColumns(_isLoadingBoard && pbAsyncBoard.Visible);

            _ = InitializeAndLoadBoardAsync();
        }

        private void SetupRealtimeNetworkSync()
        {
            _workflowTcpHandler = (s, pkt) =>
            {
                if (plnWorkFlow == null || plnWorkFlow.IsDisposed || !plnWorkFlow.IsHandleCreated) return;

                plnWorkFlow.BeginInvoke(new Action(async () =>
                {
                    if (plnWorkFlow.IsDisposed) return;
                    await LoadBoardTasksAsync(showProgressUi: false, cancelPrevious: true);
                }));
            };

            NetworkClientManager.MessageReceived += _workflowTcpHandler;
            plnWorkFlow.Disposed += (s, e) => NetworkClientManager.MessageReceived -= _workflowTcpHandler;
        }

        private void SetupBoardUI()
        {
            lblProjectFilter.Text = "View";
            cmbProject.DropDownStyle = ComboBoxStyle.DropDownList;
            cmbProject.SelectedIndexChanged += async (s, e) =>
            {
                if (!isLoadingFilters)
                    await LoadBoardTasksAsync(showProgressUi: false, cancelPrevious: true);
            };

            flpTodo.Controls.Clear();
            flpProgress.Controls.Clear();
            flpDone.Controls.Clear();

            SetupDropTarget(pnlColTodo, flpTodo, "To Do");
            SetupDropTarget(pnlColProgress, flpProgress, "In Progress");
            SetupDropTarget(pnlColDone, flpDone, "Done");
        }

        private void SetupMultithreadingControls()
        {
            btnCancelBoard = new Button
            {
                Text = "Cancel",
                Size = new Size(76, 36),
                Top = 31,
                BackColor = Color.FromArgb(220, 38, 38),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI Semibold", 9.5F, FontStyle.Bold),
                Cursor = Cursors.Hand,
                Visible = false
            };
            btnCancelBoard.FlatAppearance.BorderSize = 0;
            btnCancelBoard.Click += (s, e) =>
            {
                if (_loadCts != null && !_loadCts.IsCancellationRequested)
                {
                    UpdateStatusSafely(pbAsyncBoard.Value, "Cancelling...", Color.FromArgb(217, 119, 6));
                    _loadCts.Cancel();
                }
            };

            pbAsyncBoard = new ProgressBar
            {
                Size = new Size(190, 12),
                Minimum = 0,
                Maximum = 100,
                Value = 0,
                Visible = false
            };

            lblAsyncStatus = new Label
            {
                Text = "Updating...",
                Size = new Size(155, 18),
                Font = new Font("Segoe UI Semibold", 8.5F, FontStyle.Bold),
                ForeColor = Color.FromArgb(47, 111, 237),
                TextAlign = ContentAlignment.MiddleRight,
                Visible = false
            };

            plnWorkFlow.Controls.Add(btnCancelBoard);
            plnWorkFlow.Controls.Add(pbAsyncBoard);
            plnWorkFlow.Controls.Add(lblAsyncStatus);
        }

        private void LayoutBoardColumns(bool showProgressUi = false)
        {
            int margin = 22;
            int gap = 18;
            int totalW = plnWorkFlow.ClientSize.Width;
            int totalH = plnWorkFlow.ClientSize.Height;
            if (totalW <= 500 || totalH <= 300) return;

            int rightCursor = totalW - margin;

            if (btnCancelBoard != null)
            {
                btnCancelBoard.Visible = showProgressUi;
                if (showProgressUi)
                {
                    rightCursor -= btnCancelBoard.Width;
                    btnCancelBoard.Left = rightCursor;
                    rightCursor -= 10;
                }
            }

            cmbProject.Top = 31;
            cmbProject.Width = 210;
            rightCursor -= cmbProject.Width;
            cmbProject.Left = rightCursor;

            lblProjectFilter.Top = 34;
            lblProjectFilter.Left = cmbProject.Left - lblProjectFilter.Width - 8;

            if (pbAsyncBoard != null && lblAsyncStatus != null)
            {
                pbAsyncBoard.Visible = showProgressUi;
                lblAsyncStatus.Visible = showProgressUi;

                if (showProgressUi)
                {
                    int statusRight = totalW - margin;
                    lblAsyncStatus.Location = new Point(statusRight - lblAsyncStatus.Width, 72);
                    pbAsyncBoard.Location = new Point(lblAsyncStatus.Left - pbAsyncBoard.Width - 10, 75);
                }
            }

            int colTop = showProgressUi ? 108 : 102;
            int colWidth = (totalW - (margin * 2) - (gap * 2)) / 3;
            int colHeight = totalH - colTop - 22;

            Panel[] cols = { pnlColTodo, pnlColProgress, pnlColDone };
            FlowLayoutPanel[] flps = { flpTodo, flpProgress, flpDone };
            Label[] counts = { lblTodoCount, lblProgCount, lblDoneCount };

            for (int i = 0; i < 3; i++)
            {
                cols[i].Location = new Point(margin + i * (colWidth + gap), colTop);
                cols[i].Size = new Size(colWidth, colHeight);

                counts[i].Left = colWidth - counts[i].Width - 16;
                counts[i].Top = 16;

                flps[i].Location = new Point(14, 58);
                flps[i].Size = new Size(colWidth - 28, colHeight - 72);

                int cardW = flps[i].ClientSize.Width - 18;
                foreach (Control c in flps[i].Controls)
                {
                    if (c is Panel card)
                    {
                        card.Width = Math.Max(220, cardW);
                        LayoutCardControls(card);
                    }
                }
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

            pbAsyncBoard.Value = Math.Min(100, Math.Max(0, percentage));
            lblAsyncStatus.Text = message;
            if (color.HasValue)
                lblAsyncStatus.ForeColor = color.Value;
        }

        private void SetBoardBusyState(bool busy, bool showProgressUi)
        {
            _isLoadingBoard = busy;
            cmbProject.Enabled = !busy;
            LayoutBoardColumns(showProgressUi: busy && showProgressUi);
        }

        private async Task InitializeAndLoadBoardAsync()
        {
            await LoadFilterProjectsAsync();
            await LoadBoardTasksAsync(showProgressUi: false, cancelPrevious: true);
        }

        private async Task LoadFilterProjectsAsync()
        {
            isLoadingFilters = true;

            try
            {
                var result = await Task.Run(() =>
                {
                    bool roleColExists = true;
                    var options = new List<FilterOption>();
                    var mgrIds = new HashSet<int>();

                    using (SqlConnection conn = DbHelper.GetConnection())
                    {
                        conn.Open();

                        using (SqlCommand colCmd = new SqlCommand("SELECT COL_LENGTH('ProjectMembers', 'Role')", conn))
                        {
                            object colLen = colCmd.ExecuteScalar();
                            roleColExists = colLen != null && colLen != DBNull.Value;
                        }

                        string roleCheck = roleColExists
                            ? "CASE WHEN P.OwnerID = @UID OR LOWER(ISNULL(PM.Role, '')) = 'admin' THEN 1 ELSE 0 END"
                            : "CASE WHEN P.OwnerID = @UID THEN 1 ELSE 0 END";

                        string sql = $@"
                            SELECT DISTINCT P.ProjectID, P.ProjectName, {roleCheck} AS IsManager
                            FROM Projects P
                            LEFT JOIN ProjectMembers PM ON P.ProjectID = PM.ProjectID AND PM.UserID = @UID
                            WHERE P.OwnerID = @UID OR PM.UserID = @UID
                            ORDER BY P.ProjectName ASC";

                        using (SqlCommand cmd = new SqlCommand(sql, conn))
                        {
                            cmd.Parameters.AddWithValue("@UID", DbHelper.CurrentUserID);
                            using (SqlDataReader r = cmd.ExecuteReader())
                            {
                                while (r.Read())
                                {
                                    int pid = Convert.ToInt32(r["ProjectID"]);
                                    string pname = r["ProjectName"].ToString();
                                    bool isMgr = Convert.ToInt32(r["IsManager"]) == 1;

                                    if (isMgr) mgrIds.Add(pid);

                                    options.Add(new FilterOption
                                    {
                                        Mode = "PROJECT",
                                        ProjectID = pid,
                                        DisplayName = pname,
                                        IsManager = isMgr
                                    });
                                }
                            }
                        }
                    }

                    return (roleColExists, options, mgrIds);
                });

                if (this.IsDisposed) return;

                lock (_syncLock)
                {
                    hasRoleColumn = result.roleColExists;
                    managedProjectIds.Clear();
                    foreach (int id in result.mgrIds) managedProjectIds.Add(id);
                }

                cmbProject.Items.Clear();
                cmbProject.Items.Add(new FilterOption { Mode = "ALL", ProjectID = 0, DisplayName = "All Tasks" });
                cmbProject.Items.Add(new FilterOption { Mode = "PERSONAL", ProjectID = 0, DisplayName = "Personal Tasks" });
                foreach (var opt in result.options)
                    cmbProject.Items.Add(opt);

                cmbProject.SelectedIndex = 0;
            }
            catch (SqlException ex)
            {
                MessageBox.Show("Error loading projects filter: " + ex.Message, "Database Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                isLoadingFilters = false;
            }
        }

        public async void LoadBoardTasks()
        {
            await LoadBoardTasksAsync(showProgressUi: false, cancelPrevious: true);
        }

        private async Task LoadBoardTasksAsync(bool showProgressUi, bool cancelPrevious)
        {
            if (_isLoadingBoard && !cancelPrevious) return;

            if (cancelPrevious)
            {
                _loadCts?.Cancel();
            }

            _loadCts?.Dispose();
            _loadCts = new CancellationTokenSource();
            CancellationToken token = _loadCts.Token;

            FilterOption selected = cmbProject.SelectedItem as FilterOption ?? new FilterOption { Mode = "ALL", DisplayName = "All Tasks" };
            UpdateHeaderSubtitle(selected);

            SetBoardBusyState(true, showProgressUi);
            if (showProgressUi)
                UpdateStatusSafely(20, "Updating (20%)...", Color.FromArgb(47, 111, 237));

            IProgress<BoardProgressInfo> progress = new Progress<BoardProgressInfo>(info =>
            {
                if (showProgressUi)
                    UpdateStatusSafely(info.Percentage, info.Message, Color.FromArgb(47, 111, 237));
            });

            try
            {
                await Task.Run(() => FetchBoardTasksWorker(selected, progress, token, simulateSteps: showProgressUi), token);

                if (token.IsCancellationRequested || this.IsDisposed) return;

                List<BoardTaskItem> snapshot;
                lock (_syncLock)
                {
                    snapshot = _boardTasks.ToList();
                }

                RenderBoardCards(snapshot);

                if (showProgressUi)
                {
                    UpdateStatusSafely(100, "Updated (100%)", Color.FromArgb(22, 163, 74));
                    await Task.Delay(400);
                }
            }
            catch (OperationCanceledException)
            {
                if (showProgressUi)
                    MessageBox.Show("Board update was cancelled.", "Cancelled", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            catch (SqlException ex)
            {
                MessageBox.Show("Error loading workflow tasks: " + ex.Message, "Database Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                if (!token.IsCancellationRequested)
                    SetBoardBusyState(false, false);
            }
        }

        private void FetchBoardTasksWorker(FilterOption selected, IProgress<BoardProgressInfo> progress, CancellationToken token, bool simulateSteps)
        {
            token.ThrowIfCancellationRequested();
            var fetched = new List<BoardTaskItem>();

            progress?.Report(new BoardProgressInfo { Percentage = 50, Message = "Loading tasks (50%)..." });
            if (simulateSteps) Thread.Sleep(200);
            token.ThrowIfCancellationRequested();

            bool roleCol;
            lock (_syncLock)
            {
                roleCol = hasRoleColumn;
            }

            using (SqlConnection conn = DbHelper.GetConnection())
            {
                conn.Open();

                string adminCondition = roleCol
                    ? "(P.OwnerID = @UID OR EXISTS (SELECT 1 FROM ProjectMembers PM2 WHERE PM2.ProjectID = T.ProjectID AND PM2.UserID = @UID AND LOWER(ISNULL(PM2.Role, '')) = 'admin'))"
                    : "(P.OwnerID = @UID)";

                string whereClause;
                if (selected.Mode == "PERSONAL")
                {
                    whereClause = "T.ProjectID IS NULL AND T.AssignedTo = @UID";
                }
                else if (selected.Mode == "PROJECT")
                {
                    whereClause = selected.IsManager
                        ? "T.ProjectID = @PID"
                        : "T.ProjectID = @PID AND T.AssignedTo = @UID";
                }
                else
                {
                    whereClause = $@"
                        (T.ProjectID IS NULL AND T.AssignedTo = @UID)
                        OR (T.ProjectID IS NOT NULL AND T.AssignedTo = @UID)
                        OR (T.ProjectID IS NOT NULL AND {adminCondition})";
                }

                string sql = $@"
                    SELECT DISTINCT
                        T.TaskID,
                        T.Title,
                        ISNULL(T.Status, 'To Do') AS Status,
                        ISNULL(T.Priority, 'Medium') AS Priority,
                        T.Deadline,
                        T.ProjectID,
                        ISNULL(P.ProjectName, 'Personal') AS ProjectName,
                        T.AssignedTo,
                        ISNULL(U.FullName, U.Username) AS AssigneeName
                    FROM Tasks T
                    LEFT JOIN Projects P ON T.ProjectID = P.ProjectID
                    LEFT JOIN Users U ON T.AssignedTo = U.UserID
                    WHERE {whereClause}
                    ORDER BY T.Deadline ASC, T.TaskID DESC";

                using (SqlCommand cmd = new SqlCommand(sql, conn))
                {
                    cmd.Parameters.AddWithValue("@UID", DbHelper.CurrentUserID);
                    if (selected.Mode == "PROJECT")
                        cmd.Parameters.AddWithValue("@PID", selected.ProjectID);

                    using (SqlDataReader r = cmd.ExecuteReader())
                    {
                        while (r.Read())
                        {
                            token.ThrowIfCancellationRequested();
                            fetched.Add(new BoardTaskItem
                            {
                                TaskID = Convert.ToInt32(r["TaskID"]),
                                Title = r["Title"].ToString(),
                                Status = r["Status"].ToString(),
                                Priority = r["Priority"].ToString(),
                                Deadline = r["Deadline"] != DBNull.Value ? Convert.ToDateTime(r["Deadline"]) : DateTime.Today,
                                ProjectID = r["ProjectID"] != DBNull.Value ? (int?)Convert.ToInt32(r["ProjectID"]) : null,
                                ProjectName = r["ProjectName"].ToString(),
                                AssignedTo = r["AssignedTo"] != DBNull.Value ? Convert.ToInt32(r["AssignedTo"]) : DbHelper.CurrentUserID,
                                AssigneeName = r["AssigneeName"]?.ToString() ?? "?"
                            });
                        }
                    }
                }
            }

            progress?.Report(new BoardProgressInfo { Percentage = 85, Message = "Updating board (85%)..." });
            if (simulateSteps) Thread.Sleep(150);
            token.ThrowIfCancellationRequested();

            lock (_syncLock)
            {
                _boardTasks.Clear();
                _boardTasks.AddRange(fetched);
            }
        }

        private void UpdateHeaderSubtitle(FilterOption selected)
        {
            int mgrCount;
            lock (_syncLock)
            {
                mgrCount = managedProjectIds.Count;
            }

            if (selected.Mode == "PERSONAL")
            {
                lblPageSub.Text = "Personal Tasks · Drag a card to change its status";
            }
            else if (selected.Mode == "PROJECT")
            {
                string scopeLabel = selected.IsManager ? "Team View" : "My Tasks";
                lblPageSub.Text = $"{selected.DisplayName} ({scopeLabel}) · Drag a card to change its status";
            }
            else
            {
                string scopeLabel = mgrCount > 0 ? "All Tasks & Managed Projects" : "Personal & Project Tasks";
                lblPageSub.Text = $"{scopeLabel} · Drag a card to change its status";
            }
        }

        private void RenderBoardCards(List<BoardTaskItem> tasks)
        {
            flpTodo.SuspendLayout();
            flpProgress.SuspendLayout();
            flpDone.SuspendLayout();

            flpTodo.Controls.Clear();
            flpProgress.Controls.Clear();
            flpDone.Controls.Clear();

            int todoCount = 0, progCount = 0, doneCount = 0;

            foreach (var t in tasks)
            {
                string normStatus = t.Status.Trim().ToLower();
                FlowLayoutPanel targetFlp;

                if (normStatus == "done" || normStatus == "completed")
                {
                    targetFlp = flpDone;
                    doneCount++;
                }
                else if (normStatus == "in progress" || normStatus == "inprogress")
                {
                    targetFlp = flpProgress;
                    progCount++;
                }
                else
                {
                    targetFlp = flpTodo;
                    todoCount++;
                }

                Panel card = CreateTaskCard(t, targetFlp.ClientSize.Width - 18);
                targetFlp.Controls.Add(card);
            }

            lblTodoCount.Text = todoCount.ToString();
            lblProgCount.Text = progCount.ToString();
            lblDoneCount.Text = doneCount.ToString();

            flpTodo.ResumeLayout();
            flpProgress.ResumeLayout();
            flpDone.ResumeLayout();
        }

        private Panel CreateTaskCard(BoardTaskItem task, int width)
        {
            int cardWidth = Math.Max(220, width);
            bool isDone = task.Status.Equals("Done", StringComparison.OrdinalIgnoreCase);
            bool isOverdue = !isDone && task.Deadline.Date < DateTime.Today;
            bool isPersonal = !task.ProjectID.HasValue;

            Color stripeColor, badgeBack, badgeFore;
            string prio = task.Priority.Trim();

            if (prio.Equals("Urgent", StringComparison.OrdinalIgnoreCase))
            {
                stripeColor = Color.FromArgb(239, 68, 68);
                badgeBack = Color.FromArgb(254, 226, 226);
                badgeFore = Color.FromArgb(185, 28, 28);
            }
            else if (prio.Equals("High", StringComparison.OrdinalIgnoreCase))
            {
                stripeColor = Color.FromArgb(249, 115, 22);
                badgeBack = Color.FromArgb(255, 237, 213);
                badgeFore = Color.FromArgb(194, 65, 12);
            }
            else if (prio.Equals("Low", StringComparison.OrdinalIgnoreCase))
            {
                stripeColor = Color.FromArgb(34, 197, 94);
                badgeBack = Color.FromArgb(220, 252, 231);
                badgeFore = Color.FromArgb(22, 101, 52);
            }
            else
            {
                prio = "Medium";
                stripeColor = Color.FromArgb(245, 158, 11);
                badgeBack = Color.FromArgb(254, 243, 199);
                badgeFore = Color.FromArgb(180, 83, 9);
            }

            Panel card = new Panel
            {
                Tag = task,
                BackColor = Color.White,
                BorderStyle = BorderStyle.FixedSingle,
                Size = new Size(cardWidth, 112),
                Margin = new Padding(0, 0, 0, 14),
                Cursor = Cursors.SizeAll
            };

            Panel stripe = new Panel
            {
                BackColor = stripeColor,
                Dock = DockStyle.Left,
                Width = 5
            };

            Label lblTitle = new Label
            {
                Name = "lblTitle",
                Text = task.Title,
                Font = new Font("Segoe UI Semibold", 9.8F, FontStyle.Bold),
                ForeColor = Color.FromArgb(15, 23, 42),
                Location = new Point(18, 14),
                Size = new Size(cardWidth - 32, 24),
                AutoEllipsis = true
            };

            Label lblBadge = new Label
            {
                Name = "lblBadge",
                Text = prio,
                AutoSize = true,
                BackColor = badgeBack,
                ForeColor = badgeFore,
                Font = new Font("Segoe UI Semibold", 8F, FontStyle.Bold),
                Location = new Point(18, 62),
                Padding = new Padding(7, 2, 7, 2)
            };

            Label lblDue = new Label
            {
                Name = "lblDue",
                Text = $"Due {task.Deadline:MMM d}",
                AutoSize = true,
                Font = new Font("Segoe UI", 8.5F, isOverdue ? FontStyle.Bold : FontStyle.Regular),
                ForeColor = isOverdue ? Color.FromArgb(185, 28, 28) : Color.FromArgb(100, 116, 139),
                Top = 64
            };

            Label lblAvatar = new Label
            {
                Name = "lblAvatar",
                Text = isPersonal
                    ? "Personal"
                    : (!string.IsNullOrWhiteSpace(task.AssigneeName) ? task.AssigneeName.Substring(0, 1).ToUpper() : "?"),
                Font = new Font("Segoe UI", isPersonal ? 7.8F : 8.5F, FontStyle.Bold),
                BackColor = isPersonal ? Color.FromArgb(241, 245, 249) : Color.FromArgb(219, 234, 254),
                ForeColor = isPersonal ? Color.FromArgb(71, 85, 105) : Color.FromArgb(30, 64, 175),
                Size = new Size(isPersonal ? 62 : 34, 30),
                Top = 58,
                TextAlign = ContentAlignment.MiddleCenter
            };

            if (!isPersonal)
            {
                ToolTip tip = new ToolTip();
                tip.SetToolTip(lblAvatar, $"{task.AssigneeName} · {task.ProjectName}");
            }

            card.Controls.Add(lblAvatar);
            card.Controls.Add(lblDue);
            card.Controls.Add(lblBadge);
            card.Controls.Add(lblTitle);
            card.Controls.Add(stripe);

            LayoutCardControls(card);

            MouseEventHandler startDrag = (s, e) =>
            {
                if (e.Button == MouseButtons.Left)
                {
                    card.DoDragDrop(task, DragDropEffects.Move);
                }
            };

            card.MouseDown += startDrag;
            lblTitle.MouseDown += startDrag;
            lblBadge.MouseDown += startDrag;
            lblDue.MouseDown += startDrag;
            lblAvatar.MouseDown += startDrag;

            return card;
        }

        private void LayoutCardControls(Panel card)
        {
            int w = card.Width;
            Control title = card.Controls["lblTitle"];
            Control badge = card.Controls["lblBadge"];
            Control due = card.Controls["lblDue"];
            Control avatar = card.Controls["lblAvatar"];

            if (title != null) title.Width = w - 32;
            if (badge != null && due != null) due.Left = badge.Right + 10;
            if (avatar != null) avatar.Left = w - avatar.Width - 14;
        }

        private void SetupDropTarget(Panel colPanel, FlowLayoutPanel flp, string targetStatus)
        {
            colPanel.AllowDrop = true;
            flp.AllowDrop = true;

            DragEventHandler onDragEnter = (s, e) =>
            {
                if (e.Data.GetDataPresent(typeof(BoardTaskItem)))
                    e.Effect = DragDropEffects.Move;
                else
                    e.Effect = DragDropEffects.None;
            };

            DragEventHandler onDragDrop = async (s, e) =>
            {
                if (e.Data.GetData(typeof(BoardTaskItem)) is BoardTaskItem droppedTask)
                {
                    if (!droppedTask.Status.Equals(targetStatus, StringComparison.OrdinalIgnoreCase))
                    {
                        await UpdateTaskStatusInDbAsync(droppedTask, targetStatus);
                        await LoadBoardTasksAsync(showProgressUi: false, cancelPrevious: true);
                    }
                }
            };

            colPanel.DragEnter += onDragEnter;
            colPanel.DragDrop += onDragDrop;
            flp.DragEnter += onDragEnter;
            flp.DragDrop += onDragDrop;
        }

        private async Task UpdateTaskStatusInDbAsync(BoardTaskItem task, string newStatus)
        {
            try
            {
                await Task.Run(() =>
                {
                    using (SqlConnection conn = DbHelper.GetConnection())
                    {
                        conn.Open();
                        using (SqlCommand cmd = new SqlCommand("UPDATE Tasks SET Status = @Status WHERE TaskID = @TID", conn))
                        {
                            cmd.Parameters.AddWithValue("@Status", newStatus);
                            cmd.Parameters.AddWithValue("@TID", task.TaskID);
                            cmd.ExecuteNonQuery();
                        }

                        if (task.AssignedTo != DbHelper.CurrentUserID)
                        {
                            string moverName = string.IsNullOrWhiteSpace(DbHelper.CurrentFullName) ? "Project Lead" : DbHelper.CurrentFullName;
                            using (SqlCommand nCmd = new SqlCommand(@"
                                INSERT INTO Notifications (UserID, Title, Details, Category, IsRead, CreatedAt)
                                VALUES (@UID, @Title, @Details, 'Task', 0, GETDATE())", conn))
                            {
                                nCmd.Parameters.AddWithValue("@UID", task.AssignedTo);
                                nCmd.Parameters.AddWithValue("@Title", $"{moverName} moved your task to {newStatus}");
                                nCmd.Parameters.AddWithValue("@Details", $"\"{task.Title}\" in {task.ProjectName}");
                                nCmd.ExecuteNonQuery();
                            }
                        }
                    }
                });

                if (task.ProjectID.HasValue)
                {
                    string eventType = newStatus.Equals("Done", StringComparison.OrdinalIgnoreCase)
                        ? "TASK_COMPLETED"
                        : "TASK_UPDATED";
                    await NetworkClientManager.SendEventAsync(
                        eventType,
                        0,
                        $"Task Moved to {newStatus}",
                        $"\"{task.Title}\" ({task.ProjectName}) is now {newStatus}"
                    );
                }
            }
            catch (SqlException ex)
            {
                MessageBox.Show("Error updating task status: " + ex.Message, "Database Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void btnNavDashboard_Click(object sender, EventArgs e)
        {
            plnWorkFlow.Controls.Clear();
            pnlSBWorkFlow.Controls.Clear();

            Dashboard dashboardForm = new Dashboard();

            Control mainDashPanel = dashboardForm.Controls["plnMainDashboard"];
            Control sidebarDashPanel = dashboardForm.Controls["pnlSBMainDashboard"];

            if (mainDashPanel != null)
            {
                mainDashPanel.Dock = DockStyle.Fill;
                plnWorkFlow.Controls.Add(mainDashPanel);
            }

            if (sidebarDashPanel != null)
            {
                sidebarDashPanel.Dock = DockStyle.Fill;
                pnlSBWorkFlow.Controls.Add(sidebarDashPanel);
            }
        }

        private void btnNotifications_Click(object sender, EventArgs e)
        {
            plnWorkFlow.Controls.Clear();
            pnlSBWorkFlow.Controls.Clear();

            Notifications notificationsForm = new Notifications();

            Control[] mainNotifSearch = notificationsForm.Controls.Find("pnlMainNotif", true);
            Control[] sideNotifSearch = notificationsForm.Controls.Find("pnlSBNotif", true);

            if (mainNotifSearch.Length > 0)
            {
                Control mainNotifPanel = mainNotifSearch[0];
                mainNotifPanel.Dock = DockStyle.Fill;
                plnWorkFlow.Controls.Add(mainNotifPanel);
                mainNotifPanel.BringToFront();
            }

            if (sideNotifSearch.Length > 0)
            {
                Control sideNotifPanel = sideNotifSearch[0];
                sideNotifPanel.Dock = DockStyle.Fill;
                pnlSBWorkFlow.Controls.Add(sideNotifPanel);
                sideNotifPanel.BringToFront();
            }
        }

        private void btnProjects_Click(object sender, EventArgs e)
        {
            plnWorkFlow.Controls.Clear();
            pnlSBWorkFlow.Controls.Clear();

            Project projects = new Project();

            Control mainProjectPanel = projects.Controls["plnProject"];
            Control sidebarProjectPanel = projects.Controls["pnlSBProject"];

            if (mainProjectPanel != null)
            {
                mainProjectPanel.Dock = DockStyle.Fill;
                plnWorkFlow.Controls.Add(mainProjectPanel);
            }

            if (sidebarProjectPanel != null)
            {
                sidebarProjectPanel.Dock = DockStyle.Fill;
                pnlSBWorkFlow.Controls.Add(sidebarProjectPanel);
            }
        }

        private void btnProfile_Click(object sender, EventArgs e)
        {
            plnWorkFlow.Controls.Clear();
            pnlSBWorkFlow.Controls.Clear();

            ProfileForm profileForm = new ProfileForm();

            Control mainProfilePanel = profileForm.Controls["plnProfile"];
            Control sidebarProfilePanel = profileForm.Controls["ProfileBar"];

            if (mainProfilePanel != null)
            {
                mainProfilePanel.Dock = DockStyle.Fill;
                plnWorkFlow.Controls.Add(mainProfilePanel);
            }

            if (sidebarProfilePanel != null)
            {
                sidebarProfilePanel.Dock = DockStyle.Fill;
                pnlSBWorkFlow.Controls.Add(sidebarProfilePanel);
            }
        }

        private void WorkFlow_Load(object sender, EventArgs e)
        {
            if (!this.TopLevel)
            {
                plnWorkFlow.Dock = DockStyle.Fill;
            }
            LayoutBoardColumns(_isLoadingBoard && pbAsyncBoard.Visible);
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (_workflowTcpHandler != null)
            {
                NetworkClientManager.MessageReceived -= _workflowTcpHandler;
            }
            _loadCts?.Cancel();
            _loadCts?.Dispose();
            base.OnFormClosing(e);
        }

        private void lblProjectFilter_Click(object sender, EventArgs e) { }
        private void c4Title_Click_1(object sender, EventArgs e) { }
        private void lblTodoCount_Click(object sender, EventArgs e) { }
        private void lblPageTitle_Click_1(object sender, EventArgs e) { }
    }
}