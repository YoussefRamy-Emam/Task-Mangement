using Microsoft.Data.SqlClient;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Printing;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Windows.Forms.DataVisualization.Charting;

namespace Task_Mangement
{
    public partial class ReportProjectTeam : Form
    {
        private readonly int projectId;
        private string projectName = "Project";
        private readonly List<TaskReportItem> projectTasks = new List<TaskReportItem>();
        private readonly List<MemberProgressItem> memberProgress = new List<MemberProgressItem>();

        private readonly object _syncLock = new object();

        private CancellationTokenSource _cts;
        private bool _isBusy = false;

        private ProgressBar pbAsyncReport;
        private Label lblAsyncStatus;
        private Button btnRefreshReport;
        private Button btnCancelReport;

        private FlowLayoutPanel flpOverdue;
        private FlowLayoutPanel flpMemberProgress;

        private class TaskReportItem
        {
            public int TaskID { get; set; }
            public string Title { get; set; }
            public string Status { get; set; }
            public string Priority { get; set; }
            public DateTime? Deadline { get; set; }
            public string AssigneeName { get; set; }
        }

        private class MemberProgressItem
        {
            public string FullName { get; set; }
            public int CompletedCount { get; set; }
            public int TotalAssigned { get; set; }
        }

        private class ReportProgressInfo
        {
            public int Percentage { get; set; }
            public string StatusMessage { get; set; }
        }

        public ReportProjectTeam() : this(0) { }

        public ReportProjectTeam(int projectId)
        {
            this.projectId = projectId;
            InitializeComponent();
            SetupDynamicContainers();
            SetupMultithreadingControls();
            LayoutHeaderAndCards(showProgressRow: false);
            plnReport.Resize += (s, e) => LayoutHeaderAndCards(_isBusy);
            WireExportButtons();
        }

        private async void ReportProjectTeam_Load(object sender, EventArgs e)
        {
            LayoutHeaderAndCards(showProgressRow: false);
            // التحميل الأولي يتم بصمت بدون إظهار شريط التحميل؛ يظهر فقط عند الضغط على Refresh
            await StartAsyncReportGeneration(showProgressUi: false);
        }

        private void SetupMultithreadingControls()
        {
            btnRefreshReport = new Button
            {
                Text = "Refresh",
                Size = new Size(82, 34),
                BackColor = Color.FromArgb(47, 111, 237),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI Semibold", 9F, FontStyle.Bold),
                Cursor = Cursors.Hand
            };
            btnRefreshReport.FlatAppearance.BorderSize = 0;
            btnRefreshReport.Click += async (s, e) => await StartAsyncReportGeneration(showProgressUi: true);

            btnCancelReport = new Button
            {
                Text = "Cancel",
                Size = new Size(74, 34),
                BackColor = Color.FromArgb(220, 38, 38),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI Semibold", 9F, FontStyle.Bold),
                Cursor = Cursors.Hand,
                Visible = false
            };
            btnCancelReport.FlatAppearance.BorderSize = 0;
            btnCancelReport.Click += (s, e) =>
            {
                if (_cts != null && !_cts.IsCancellationRequested)
                {
                    UpdateStatusSafely(pbAsyncReport.Value, "Cancelling...", Color.FromArgb(217, 119, 6));
                    _cts.Cancel();
                }
            };

            pbAsyncReport = new ProgressBar
            {
                Size = new Size(280, 12),
                Minimum = 0,
                Maximum = 100,
                Value = 0,
                Visible = false
            };

            lblAsyncStatus = new Label
            {
                Text = "Refreshing...",
                Size = new Size(175, 20),
                Font = new Font("Segoe UI Semibold", 8.8F, FontStyle.Bold),
                ForeColor = Color.FromArgb(47, 111, 237),
                TextAlign = ContentAlignment.MiddleLeft,
                Visible = false
            };

            pnlHeader.Controls.Add(btnRefreshReport);
            pnlHeader.Controls.Add(btnCancelReport);
            pnlHeader.Controls.Add(pbAsyncReport);
            pnlHeader.Controls.Add(lblAsyncStatus);
        }

        private void LayoutHeaderAndCards(bool showProgressRow)
        {
            int margin = 24;
            int contentWidth = Math.Max(920, plnReport.ClientSize.Width - (margin * 2));
            int headerHeight = showProgressRow ? 98 : 74;

            pnlHeader.Location = new Point(margin, 16);
            pnlHeader.Size = new Size(contentWidth, headerHeight);

            int topRowY = 18;
            int gap = 8;
            int rightCursor = pnlHeader.Width - 16;

            if (btnClose != null)
            {
                btnClose.Size = new Size(72, 34);
                rightCursor -= btnClose.Width;
                btnClose.Location = new Point(rightCursor, topRowY);
                btnClose.BringToFront();
                rightCursor -= gap;
            }

            if (btnCancelReport != null)
            {
                btnCancelReport.Visible = showProgressRow;
                if (showProgressRow)
                {
                    rightCursor -= btnCancelReport.Width;
                    btnCancelReport.Location = new Point(rightCursor, topRowY);
                    rightCursor -= gap;
                }
            }

            if (btnRefreshReport != null)
            {
                rightCursor -= btnRefreshReport.Width;
                btnRefreshReport.Location = new Point(rightCursor, topRowY);
                rightCursor -= gap;
            }

            if (btnExportExcel != null)
            {
                btnExportExcel.Size = new Size(102, 34);
                rightCursor -= btnExportExcel.Width;
                btnExportExcel.Location = new Point(rightCursor, topRowY);
                rightCursor -= gap;
            }

            if (btnExportPdf != null)
            {
                btnExportPdf.Size = new Size(96, 34);
                rightCursor -= btnExportPdf.Width;
                btnExportPdf.Location = new Point(rightCursor, topRowY);
                rightCursor -= gap;
            }

            if (btnExportCsv != null)
            {
                btnExportCsv.Size = new Size(96, 34);
                rightCursor -= btnExportCsv.Width;
                btnExportCsv.Location = new Point(rightCursor, topRowY);
            }

            if (lblAsyncStatus != null && pbAsyncReport != null)
            {
                pbAsyncReport.Visible = showProgressRow;
                lblAsyncStatus.Visible = showProgressRow;

                if (showProgressRow)
                {
                    int statusRightEdge = pnlHeader.Width - 16;
                    lblAsyncStatus.Size = new Size(165, 20);
                    lblAsyncStatus.Location = new Point(statusRightEdge - lblAsyncStatus.Width, 62);

                    int barWidth = Math.Max(180, (statusRightEdge - lblAsyncStatus.Width - 12) - btnExportCsv.Left);
                    pbAsyncReport.Size = new Size(barWidth, 12);
                    pbAsyncReport.Location = new Point(lblAsyncStatus.Left - pbAsyncReport.Width - 10, 66);
                }
            }

            int topCardsY = pnlHeader.Bottom + 16;
            int cardGap = 20;
            int cardWidth = (contentWidth - cardGap) / 2;

            pnlCardStatus.Location = new Point(margin, topCardsY);
            pnlCardStatus.Size = new Size(cardWidth, 290);

            pnlCardPriority.Location = new Point(margin + cardWidth + cardGap, topCardsY);
            pnlCardPriority.Size = new Size(cardWidth, 290);

            int bottomCardsY = topCardsY + 290 + 18;
            panel1.Location = new Point(margin, bottomCardsY);
            panel1.Size = new Size(cardWidth, 320);

            pnlCardCompleted.Location = new Point(margin + cardWidth + cardGap, bottomCardsY);
            pnlCardCompleted.Size = new Size(cardWidth, 320);

            // فك الـ Dock وإجبار الدائرة على البقاء في النصف الأيسر فقط بعيداً تماماً عن الكلام
            int chartSide = 195;
            if (chart1 != null)
            {
                chart1.Dock = DockStyle.None;
                chart1.Anchor = AnchorStyles.Top | AnchorStyles.Left;
                chart1.Location = new Point(20, 56);
                chart1.Size = new Size(chartSide, chartSide);
                chart1.Legends.Clear();

                if (chart1.ChartAreas.Count > 0)
                {
                    chart1.ChartAreas[0].Position = new ElementPosition(0, 0, 100, 100);
                    chart1.ChartAreas[0].InnerPlotPosition = new ElementPosition(5, 5, 90, 90);
                }
            }

            // وضع نصوص الـ Legend في النصف الأيمن من الكارت بمسافة واضحة بعد الدائرة
            int legendX = chartSide + 48;
            Label[] legendLabels = { lblLegendTodo, lblLegendDone, lblLegendProgress };
            int[] legendYs = { 98, 140, 182 };

            for (int i = 0; i < legendLabels.Length; i++)
            {
                if (legendLabels[i] != null)
                {
                    if (legendLabels[i].Parent != pnlCardStatus)
                        pnlCardStatus.Controls.Add(legendLabels[i]);

                    legendLabels[i].Anchor = AnchorStyles.Top | AnchorStyles.Left;
                    legendLabels[i].Location = new Point(legendX, legendYs[i]);
                    legendLabels[i].BringToFront();
                }
            }

            if (lblCardStatusTitle != null)
                lblCardStatusTitle.BringToFront();

            // توزيع أعمدة الـ Priority وتسمياتها أسفل الأعمدة بوضوح
            int colStep = (cardWidth - 60) / 4;
            int firstColX = 42;
            Panel[] bars = { pnlBarUrgent, pnlBarHigh, pnlBarMed, pnlBarLow };
            Label[] vals = { lblValUrgent, lblValHigh, lblValMed, lblValLow };
            Label[] tags = { lblTagUrgent, lblTagHigh, lblTagMed, lblTagLow };
            string[] tagNames = { "Urgent", "High", "Medium", "Low" };

            for (int i = 0; i < 4; i++)
            {
                int cx = firstColX + (i * colStep);
                if (bars[i] != null)
                {
                    bars[i].Width = 38;
                    bars[i].Left = cx;
                }
                if (vals[i] != null)
                {
                    vals[i].Width = 38;
                    vals[i].Left = cx;
                    vals[i].TextAlign = ContentAlignment.MiddleCenter;
                }
                if (tags[i] != null)
                {
                    tags[i].Text = tagNames[i];
                    tags[i].AutoSize = false;
                    tags[i].Width = 64;
                    tags[i].Height = 22;
                    tags[i].Left = cx - 13;
                    tags[i].Top = 242;
                    tags[i].TextAlign = ContentAlignment.MiddleCenter;
                    tags[i].Visible = true;
                    tags[i].BringToFront();
                }
            }

            label1.Top = panel1.Height - 28;
            if (flpOverdue != null)
                flpOverdue.Size = new Size(panel1.Width - 32, panel1.Height - 90);
            if (flpMemberProgress != null)
                flpMemberProgress.Size = new Size(pnlCardCompleted.Width - 30, pnlCardCompleted.Height - 70);
        }

        private void SetupDynamicContainers()
        {
            this.StartPosition = FormStartPosition.CenterParent;
            this.WindowState = FormWindowState.Maximized;
            plnReport.AutoScroll = true;

            panel3.Visible = false;
            panel2.Visible = false;

            flpOverdue = new FlowLayoutPanel
            {
                Location = new Point(16, 52),
                Size = new Size(panel1.Width - 32, panel1.Height - 90),
                AutoScroll = true,
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false,
                BackColor = Color.White
            };
            panel1.Controls.Add(flpOverdue);

            Control[] staticMemberControls = {
                lblSara, pbSara, lblSaraCount,
                lblMona, pbMona, lblMonaCount,
                lblYousef, pbYousef, lblYousefCount,
                lblAhmed, pbAhmed, lblAhmedCount
            };
            foreach (Control c in staticMemberControls)
            {
                if (c != null) c.Visible = false;
            }

            flpMemberProgress = new FlowLayoutPanel
            {
                Location = new Point(15, 55),
                Size = new Size(pnlCardCompleted.Width - 30, pnlCardCompleted.Height - 70),
                AutoScroll = true,
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false,
                BackColor = Color.White
            };
            pnlCardCompleted.Controls.Add(flpMemberProgress);
        }

        private void WireExportButtons()
        {
            btnExportCsv.Click += async (s, e) => await ExportReportFileAsync("csv");
            btnExportExcel.Click += async (s, e) => await ExportReportFileAsync("xls");
            btnExportPdf.Click += (s, e) => ExportToPdfPrint();
        }

        private void UpdateStatusSafely(int percentage, string message, Color? textColor = null)
        {
            if (this.IsDisposed || !this.IsHandleCreated) return;

            if (this.InvokeRequired)
            {
                this.Invoke(new Action(() => UpdateStatusSafely(percentage, message, textColor)));
                return;
            }

            pbAsyncReport.Value = Math.Min(100, Math.Max(0, percentage));
            lblAsyncStatus.Text = message;
            if (textColor.HasValue)
                lblAsyncStatus.ForeColor = textColor.Value;
        }

        private void SetControlsBusyState(bool busy, bool showProgressUi)
        {
            _isBusy = busy;
            btnRefreshReport.Enabled = !busy;
            btnExportCsv.Enabled = !busy;
            btnExportExcel.Enabled = !busy;
            btnExportPdf.Enabled = !busy;
            LayoutHeaderAndCards(showProgressRow: busy && showProgressUi);
        }

        private async Task StartAsyncReportGeneration(bool showProgressUi)
        {
            if (_isBusy) return;

            _cts?.Dispose();
            _cts = new CancellationTokenSource();
            CancellationToken token = _cts.Token;

            SetControlsBusyState(true, showProgressUi);
            if (showProgressUi)
                UpdateStatusSafely(15, "Refreshing (15%)...", Color.FromArgb(47, 111, 237));

            IProgress<ReportProgressInfo> progress = new Progress<ReportProgressInfo>(info =>
            {
                if (showProgressUi)
                    UpdateStatusSafely(info.Percentage, info.StatusMessage, Color.FromArgb(47, 111, 237));
            });

            try
            {
                await Task.Run(() => FetchAndProcessReportWorker(progress, token, simulateSteps: showProgressUi), token);

                RenderAllChartsAndCards();
                if (showProgressUi)
                {
                    UpdateStatusSafely(100, "Completed (100%)", Color.FromArgb(22, 163, 74));
                    await Task.Delay(500);
                }
            }
            catch (OperationCanceledException)
            {
                MessageBox.Show("Report refresh was cancelled.", "Operation Cancelled", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            catch (SqlException ex)
            {
                MessageBox.Show("Database error while generating report: " + ex.Message, "Database Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error generating report: " + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                SetControlsBusyState(false, false);
            }
        }

        private void FetchAndProcessReportWorker(IProgress<ReportProgressInfo> progress, CancellationToken token, bool simulateSteps)
        {
            token.ThrowIfCancellationRequested();

            int targetProjectId = projectId;
            var tempTasks = new List<TaskReportItem>();
            var tempMembers = new List<MemberProgressItem>();
            string resolvedProjectName = "Project";

            progress?.Report(new ReportProgressInfo { Percentage = 30, StatusMessage = "Connecting (30%)..." });
            if (simulateSteps) Thread.Sleep(250);
            token.ThrowIfCancellationRequested();

            using (SqlConnection conn = DbHelper.GetConnection())
            {
                conn.Open();

                if (targetProjectId == 0)
                {
                    string fbSql = @"SELECT TOP 1 P.ProjectID 
                                     FROM Projects P
                                     LEFT JOIN ProjectMembers PM ON P.ProjectID = PM.ProjectID
                                     WHERE P.OwnerID = @UID OR PM.UserID = @UID
                                     ORDER BY P.ProjectID DESC";
                    using (SqlCommand fbCmd = new SqlCommand(fbSql, conn))
                    {
                        fbCmd.Parameters.AddWithValue("@UID", DbHelper.CurrentUserID);
                        object res = fbCmd.ExecuteScalar();
                        if (res != null) targetProjectId = Convert.ToInt32(res);
                    }
                }

                if (targetProjectId == 0)
                {
                    lock (_syncLock)
                    {
                        projectTasks.Clear();
                        memberProgress.Clear();
                    }
                    return;
                }

                token.ThrowIfCancellationRequested();
                progress?.Report(new ReportProgressInfo { Percentage = 65, StatusMessage = "Loading data (65%)..." });
                if (simulateSteps) Thread.Sleep(250);
                token.ThrowIfCancellationRequested();

                string batchSql = @"
                    SELECT ProjectName FROM Projects WHERE ProjectID = @PID;

                    SELECT T.TaskID, T.Title, ISNULL(T.Status, 'To Do') AS Status,
                           ISNULL(T.Priority, 'Medium') AS Priority, T.Deadline,
                           ISNULL(U.FullName, 'Unassigned') AS AssigneeName
                    FROM Tasks T
                    LEFT JOIN Users U ON T.AssignedTo = U.UserID
                    WHERE T.ProjectID = @PID
                    ORDER BY T.Deadline ASC;

                    SELECT U.FullName,
                           (SELECT COUNT(*) FROM Tasks T WHERE T.ProjectID = @PID AND T.AssignedTo = U.UserID AND LOWER(T.Status) = 'done') AS CompletedCount,
                           (SELECT COUNT(*) FROM Tasks T WHERE T.ProjectID = @PID AND T.AssignedTo = U.UserID) AS TotalAssigned
                    FROM Users U
                    WHERE U.UserID IN (
                        SELECT OwnerID FROM Projects WHERE ProjectID = @PID
                        UNION
                        SELECT UserID FROM ProjectMembers WHERE ProjectID = @PID
                    )
                    ORDER BY CompletedCount DESC, U.FullName ASC;";

                using (SqlCommand cmd = new SqlCommand(batchSql, conn))
                {
                    cmd.Parameters.AddWithValue("@PID", targetProjectId);
                    using (SqlDataReader r = cmd.ExecuteReader())
                    {
                        if (r.Read() && r["ProjectName"] != DBNull.Value)
                            resolvedProjectName = r["ProjectName"].ToString();

                        if (r.NextResult())
                        {
                            while (r.Read())
                            {
                                token.ThrowIfCancellationRequested();
                                tempTasks.Add(new TaskReportItem
                                {
                                    TaskID = Convert.ToInt32(r["TaskID"]),
                                    Title = r["Title"].ToString(),
                                    Status = r["Status"].ToString(),
                                    Priority = r["Priority"].ToString(),
                                    Deadline = r["Deadline"] != DBNull.Value ? (DateTime?)Convert.ToDateTime(r["Deadline"]) : null,
                                    AssigneeName = r["AssigneeName"].ToString()
                                });
                            }
                        }

                        if (r.NextResult())
                        {
                            while (r.Read())
                            {
                                token.ThrowIfCancellationRequested();
                                tempMembers.Add(new MemberProgressItem
                                {
                                    FullName = r["FullName"].ToString(),
                                    CompletedCount = Convert.ToInt32(r["CompletedCount"]),
                                    TotalAssigned = Convert.ToInt32(r["TotalAssigned"])
                                });
                            }
                        }
                    }
                }
            }

            token.ThrowIfCancellationRequested();

            lock (_syncLock)
            {
                projectName = resolvedProjectName;
                projectTasks.Clear();
                projectTasks.AddRange(tempTasks);

                memberProgress.Clear();
                memberProgress.AddRange(tempMembers);
            }

            progress?.Report(new ReportProgressInfo { Percentage = 95, StatusMessage = "Rendering (95%)..." });
        }

        private void RenderAllChartsAndCards()
        {
            List<TaskReportItem> tasksSnapshot;
            List<MemberProgressItem> membersSnapshot;
            string currentProjectName;

            lock (_syncLock)
            {
                tasksSnapshot = projectTasks.ToList();
                membersSnapshot = memberProgress.ToList();
                currentProjectName = projectName;
            }

            int total = tasksSnapshot.Count;
            lblReportsSubtitle.Text = $"{currentProjectName} · {total} {(total == 1 ? "task" : "tasks")} · as of {DateTime.Now:MMM d yyyy}";

            RenderStatusDoughnutChart(tasksSnapshot);
            RenderPriorityBars(tasksSnapshot);
            RenderOverdueTasks(tasksSnapshot);
            RenderCompletedPerPerson(membersSnapshot);
        }

        private void RenderStatusDoughnutChart(List<TaskReportItem> tasks)
        {
            int total = tasks.Count;
            int todoCount = tasks.Count(t => t.Status.Equals("To Do", StringComparison.OrdinalIgnoreCase) || t.Status.Equals("Todo", StringComparison.OrdinalIgnoreCase));
            int progressCount = tasks.Count(t => t.Status.Equals("In Progress", StringComparison.OrdinalIgnoreCase));
            int doneCount = tasks.Count(t => t.Status.Equals("Done", StringComparison.OrdinalIgnoreCase));

            int todoPct = total > 0 ? (int)Math.Round((double)todoCount / total * 100) : 0;
            int donePct = total > 0 ? (int)Math.Round((double)doneCount / total * 100) : 0;
            int progPct = total > 0 ? (int)Math.Round((double)progressCount / total * 100) : 0;

            lblLegendTodo.Text = $"■  To do · {todoCount} ({todoPct}%)";
            lblLegendDone.Text = $"■  Done · {doneCount} ({donePct}%)";
            lblLegendProgress.Text = $"■  In progress · {progressCount} ({progPct}%)";

            lblLegendTodo.BringToFront();
            lblLegendDone.BringToFront();
            lblLegendProgress.BringToFront();
            lblCardStatusTitle.BringToFront();

            Series s = chart1.Series[0];
            s.Points.Clear();

            if (total == 0)
            {
                DataPoint emptyPt = new DataPoint(0D, 1D) { Color = Color.FromArgb(229, 231, 235) };
                s.Points.Add(emptyPt);
                return;
            }

            if (todoCount > 0)
                s.Points.Add(new DataPoint(0D, todoCount) { Color = Color.Silver });
            if (doneCount > 0)
                s.Points.Add(new DataPoint(0D, doneCount) { Color = Color.FromArgb(34, 197, 94) });
            if (progressCount > 0)
                s.Points.Add(new DataPoint(0D, progressCount) { Color = Color.FromArgb(47, 111, 237) });
        }

        private void RenderPriorityBars(List<TaskReportItem> tasks)
        {
            int urgent = tasks.Count(t => t.Priority.Equals("Urgent", StringComparison.OrdinalIgnoreCase));
            int high = tasks.Count(t => t.Priority.Equals("High", StringComparison.OrdinalIgnoreCase));
            int med = tasks.Count(t => t.Priority.Equals("Medium", StringComparison.OrdinalIgnoreCase));
            int low = tasks.Count(t => t.Priority.Equals("Low", StringComparison.OrdinalIgnoreCase));

            int maxVal = Math.Max(1, new[] { urgent, high, med, low }.Max());
            int baseBottom = 232;
            int maxBarHeight = 148;

            UpdateSinglePriorityBar(pnlBarUrgent, lblValUrgent, urgent, maxVal, baseBottom, maxBarHeight);
            UpdateSinglePriorityBar(pnlBarHigh, lblValHigh, high, maxVal, baseBottom, maxBarHeight);
            UpdateSinglePriorityBar(pnlBarMed, lblValMed, med, maxVal, baseBottom, maxBarHeight);
            UpdateSinglePriorityBar(pnlBarLow, lblValLow, low, maxVal, baseBottom, maxBarHeight);
        }

        private void UpdateSinglePriorityBar(Panel bar, Label valLabel, int count, int maxVal, int baseBottom, int maxBarHeight)
        {
            valLabel.Text = count.ToString();
            int h = count == 0 ? 6 : Math.Max(22, (int)Math.Round((double)count / maxVal * maxBarHeight));
            bar.Height = h;
            bar.Top = baseBottom - h;
            valLabel.Top = bar.Top - valLabel.Height - 4;
        }

        private void RenderOverdueTasks(List<TaskReportItem> tasks)
        {
            flpOverdue.SuspendLayout();
            flpOverdue.Controls.Clear();

            var openTasks = tasks.Where(t => !t.Status.Equals("Done", StringComparison.OrdinalIgnoreCase)).ToList();
            var overdueTasks = openTasks
                .Where(t => t.Deadline.HasValue && t.Deadline.Value.Date < DateTime.Today)
                .OrderBy(t => t.Deadline.Value)
                .ToList();

            label1.Text = $"{overdueTasks.Count} of {openTasks.Count} open tasks are past their deadline";

            if (overdueTasks.Count == 0)
            {
                Label lblNone = new Label
                {
                    Text = "No overdue tasks! Everything is on schedule.",
                    Font = new Font("Segoe UI", 9.8F, FontStyle.Regular),
                    ForeColor = Color.FromArgb(34, 197, 94),
                    AutoSize = true,
                    Margin = new Padding(4, 14, 0, 0)
                };
                flpOverdue.Controls.Add(lblNone);
            }
            else
            {
                int rowW = flpOverdue.ClientSize.Width - 22;
                foreach (var task in overdueTasks)
                {
                    Panel row = new Panel
                    {
                        BackColor = Color.FromArgb(254, 242, 242),
                        Size = new Size(rowW, 44),
                        Margin = new Padding(0, 0, 0, 10)
                    };

                    Label lblT = new Label
                    {
                        Text = task.Title,
                        Font = new Font("Segoe UI Semibold", 9.5F, FontStyle.Bold),
                        ForeColor = Color.FromArgb(17, 24, 39),
                        Location = new Point(12, 10),
                        Size = new Size(195, 24),
                        AutoEllipsis = true
                    };

                    Label lblU = new Label
                    {
                        Text = task.AssigneeName.Split(' ')[0],
                        Font = new Font("Segoe UI", 9.5F),
                        ForeColor = Color.FromArgb(107, 114, 128),
                        Location = new Point(215, 10),
                        Size = new Size(105, 24),
                        AutoEllipsis = true
                    };

                    Label lblD = new Label
                    {
                        Text = task.Deadline.Value.ToString("MMM dd"),
                        Font = new Font("Segoe UI Semibold", 9.5F, FontStyle.Bold),
                        ForeColor = Color.FromArgb(220, 38, 38),
                        Location = new Point(rowW - 85, 10),
                        Size = new Size(75, 24),
                        TextAlign = ContentAlignment.MiddleRight
                    };

                    row.Controls.Add(lblT);
                    row.Controls.Add(lblU);
                    row.Controls.Add(lblD);
                    flpOverdue.Controls.Add(row);
                }
            }

            flpOverdue.ResumeLayout();
        }

        private void RenderCompletedPerPerson(List<MemberProgressItem> members)
        {
            flpMemberProgress.SuspendLayout();
            flpMemberProgress.Controls.Clear();

            int maxCompleted = Math.Max(1, members.Any() ? members.Max(m => m.CompletedCount) : 1);
            int rowW = flpMemberProgress.ClientSize.Width - 22;

            foreach (var m in members)
            {
                Panel row = new Panel
                {
                    Size = new Size(rowW, 38),
                    Margin = new Padding(0, 0, 0, 10),
                    BackColor = Color.White
                };

                string firstName = m.FullName.Split(' ')[0];
                Label lblName = new Label
                {
                    Text = firstName,
                    Font = new Font("Segoe UI", 10F),
                    ForeColor = Color.FromArgb(55, 65, 81),
                    Location = new Point(0, 6),
                    Size = new Size(82, 25),
                    AutoEllipsis = true
                };

                int pct = m.CompletedCount == 0 ? 0 : (int)Math.Round((double)m.CompletedCount / maxCompleted * 100);
                ProgressBar pb = new ProgressBar
                {
                    Location = new Point(88, 12),
                    Size = new Size(rowW - 135, 12),
                    Value = Math.Min(100, Math.Max(0, pct))
                };

                Label lblCnt = new Label
                {
                    Text = m.CompletedCount.ToString(),
                    Font = new Font("Segoe UI", 10F, FontStyle.Bold),
                    ForeColor = Color.FromArgb(17, 24, 39),
                    Location = new Point(rowW - 36, 6),
                    Size = new Size(32, 25),
                    TextAlign = ContentAlignment.MiddleRight
                };

                row.Controls.Add(lblName);
                row.Controls.Add(pb);
                row.Controls.Add(lblCnt);
                flpMemberProgress.Controls.Add(row);
            }

            flpMemberProgress.ResumeLayout();
        }

        private async Task ExportReportFileAsync(string ext)
        {
            using (SaveFileDialog sfd = new SaveFileDialog())
            {
                sfd.Filter = ext == "csv" ? "CSV File (*.csv)|*.csv" : "Excel File (*.xls)|*.xls";
                sfd.FileName = $"{projectName}_Report_{DateTime.Now:yyyyMMdd}.{ext}";

                if (sfd.ShowDialog() == DialogResult.OK)
                {
                    string filePath = sfd.FileName;
                    SetControlsBusyState(true, showProgressUi: true);
                    UpdateStatusSafely(30, "Exporting...", Color.FromArgb(47, 111, 237));

                    try
                    {
                        await Task.Run(() =>
                        {
                            List<TaskReportItem> snapshot;
                            string pName;
                            lock (_syncLock)
                            {
                                snapshot = projectTasks.ToList();
                                pName = projectName;
                            }

                            StringBuilder sb = new StringBuilder();
                            sb.AppendLine($"Project Report: {pName}");
                            sb.AppendLine($"Generated On: {DateTime.Now:yyyy-MM-dd HH:mm}");
                            sb.AppendLine();
                            sb.AppendLine("Task ID,Title,Status,Priority,Assigned To,Deadline");

                            foreach (var t in snapshot)
                            {
                                string dl = t.Deadline.HasValue ? t.Deadline.Value.ToString("yyyy-MM-dd") : "None";
                                string safeTitle = $"\"{t.Title.Replace("\"", "\"\"")}\"";
                                sb.AppendLine($"{t.TaskID},{safeTitle},{t.Status},{t.Priority},{t.AssigneeName},{dl}");
                            }

                            File.WriteAllText(filePath, sb.ToString(), Encoding.UTF8);
                        });

                        UpdateStatusSafely(100, "Export Completed!", Color.FromArgb(22, 163, 74));
                        MessageBox.Show("Report exported successfully!", "Export Complete", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show("Failed to export file: " + ex.Message, "Export Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }
                    finally
                    {
                        SetControlsBusyState(false, false);
                    }
                }
            }
        }

        private void ExportToPdfPrint()
        {
            using (PrintDocument pd = new PrintDocument())
            {
                pd.DocumentName = $"{projectName}_Report";
                pd.PrintPage += (s, e) =>
                {
                    Bitmap bmp = new Bitmap(plnReport.Width, plnReport.Height);
                    plnReport.DrawToBitmap(bmp, new Rectangle(0, 0, plnReport.Width, plnReport.Height));
                    float ratio = Math.Min((float)e.MarginBounds.Width / bmp.Width, (float)e.MarginBounds.Height / bmp.Height);
                    e.Graphics.DrawImage(bmp, e.MarginBounds.Left, e.MarginBounds.Top, bmp.Width * ratio, bmp.Height * ratio);
                };

                using (PrintDialog dlg = new PrintDialog { Document = pd })
                {
                    if (dlg.ShowDialog() == DialogResult.OK)
                    {
                        pd.Print();
                    }
                }
            }
        }

        private void lblReportsSubtitle_Click(object sender, EventArgs e) { }

        private void btnClose_Click(object sender, EventArgs e)
        {
            _cts?.Cancel();
            this.Close();
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            _cts?.Cancel();
            _cts?.Dispose();
            base.OnFormClosing(e);
        }
    }
}