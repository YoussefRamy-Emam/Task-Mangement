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
    public partial class ReportForm : Form
    {
        private readonly List<UserTaskReportItem> userTasks = new List<UserTaskReportItem>();
        private readonly object _syncLock = new object();

        private CancellationTokenSource _cts;
        private bool _isBusy = false;

        private ProgressBar pbAsyncReport;
        private Label lblAsyncStatus;
        private Button btnRefreshReport;
        private Button btnCancelReport;

        private FlowLayoutPanel flpOverdue;

        private class UserTaskReportItem
        {
            public int TaskID { get; set; }
            public string Title { get; set; }
            public string Status { get; set; }
            public string Priority { get; set; }
            public DateTime? Deadline { get; set; }
            public string ProjectName { get; set; }
        }

        private class ReportProgressInfo
        {
            public int Percentage { get; set; }
            public string StatusMessage { get; set; }
        }

        public ReportForm()
        {
            InitializeComponent();
            SetupDynamicLayout();
            SetupMultithreadingControls();
            LayoutHeaderAndCards(showProgressRow: false);
            plnReport.Resize += (s, e) => LayoutHeaderAndCards(_isBusy);
            WireExportButtons();

            // بدء التحميل في الخلفية فوراً سواء فُتحت الشاشة مستقلة أو داخل MainBarForm
            _ = StartAsyncReportGeneration(showProgressUi: false);
        }

        private void SetupDynamicLayout()
        {
            plnReport.AutoScroll = true;

            pnlOverdue1.Visible = false;
            pnlOverdue2.Visible = false;

            flpOverdue = new FlowLayoutPanel
            {
                Location = new Point(20, 52),
                Size = new Size(pnlCardOverdue.Width - 40, pnlCardOverdue.Height - 92),
                AutoScroll = true,
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false,
                BackColor = Color.White
            };
            pnlCardOverdue.Controls.Add(flpOverdue);
        }

        private void SetupMultithreadingControls()
        {
            btnRefreshReport = new Button
            {
                Text = "Refresh",
                Size = new Size(84, 34),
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

            pnlHeader.Location = new Point(margin, 20);
            pnlHeader.Size = new Size(contentWidth, headerHeight);

            int topRowY = 18;
            int gap = 8;
            int rightCursor = pnlHeader.Width - 16;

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
                btnExportExcel.Size = new Size(104, 34);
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

            int topCardsY = pnlHeader.Bottom + 18;
            int cardGap = 20;
            int cardWidth = (contentWidth - cardGap) / 2;

            pnlCardStatus.Location = new Point(margin, topCardsY);
            pnlCardStatus.Size = new Size(cardWidth, 290);

            pnlCardPriority.Location = new Point(margin + cardWidth + cardGap, topCardsY);
            pnlCardPriority.Size = new Size(cardWidth, 290);

            // فك Dock.Fill عن chart1 ووضع الدائرة في النصف الأيسر والكلام بجانبها في النصف الأيمن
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

            int legendX = chartSide + 48;
            Label[] legendLabels = { lblLegendTodo, label1, lblLegendProgress };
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

            // توزيع أعمدة Priority وتسمياتها أسفل الأعمدة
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

            // كارت Overdue tasks العريض أسفل الكارتين
            int bottomCardY = topCardsY + 290 + 18;
            pnlCardOverdue.Location = new Point(margin, bottomCardY);
            pnlCardOverdue.Size = new Size(contentWidth, 315);
            lblOverdueFooter.Top = pnlCardOverdue.Height - 28;

            if (flpOverdue != null)
            {
                flpOverdue.Size = new Size(pnlCardOverdue.Width - 40, pnlCardOverdue.Height - 90);
            }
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

        public async void LoadUserReportData()
        {
            await StartAsyncReportGeneration(showProgressUi: false);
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
                await Task.Run(() => FetchUserReportWorker(progress, token, simulateSteps: showProgressUi), token);

                if (token.IsCancellationRequested || this.IsDisposed) return;

                RenderReportUI();
                if (showProgressUi)
                {
                    UpdateStatusSafely(100, "Completed (100%)", Color.FromArgb(22, 163, 74));
                    await Task.Delay(450);
                }
            }
            catch (OperationCanceledException)
            {
                MessageBox.Show("Report refresh was cancelled.", "Operation Cancelled", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            catch (SqlException ex)
            {
                MessageBox.Show("Error loading user report: " + ex.Message, "Database Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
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

        private void FetchUserReportWorker(IProgress<ReportProgressInfo> progress, CancellationToken token, bool simulateSteps)
        {
            token.ThrowIfCancellationRequested();
            var tempTasks = new List<UserTaskReportItem>();

            progress?.Report(new ReportProgressInfo { Percentage = 35, StatusMessage = "Loading tasks (35%)..." });
            if (simulateSteps) Thread.Sleep(220);
            token.ThrowIfCancellationRequested();

            using (SqlConnection conn = DbHelper.GetConnection())
            {
                string query = @"
                    SELECT DISTINCT
                        T.TaskID,
                        T.Title,
                        ISNULL(T.Status, 'To Do') AS Status,
                        ISNULL(T.Priority, 'Medium') AS Priority,
                        T.Deadline,
                        ISNULL(P.ProjectName, 'Personal') AS ProjectName
                    FROM Tasks T
                    LEFT JOIN Projects P ON T.ProjectID = P.ProjectID
                    WHERE T.AssignedTo = @UID
                    ORDER BY T.Deadline ASC";

                using (SqlCommand cmd = new SqlCommand(query, conn))
                {
                    cmd.Parameters.AddWithValue("@UID", DbHelper.CurrentUserID);
                    conn.Open();

                    using (SqlDataReader r = cmd.ExecuteReader())
                    {
                        while (r.Read())
                        {
                            token.ThrowIfCancellationRequested();
                            tempTasks.Add(new UserTaskReportItem
                            {
                                TaskID = Convert.ToInt32(r["TaskID"]),
                                Title = r["Title"].ToString(),
                                Status = r["Status"].ToString(),
                                Priority = r["Priority"].ToString(),
                                Deadline = r["Deadline"] != DBNull.Value ? (DateTime?)Convert.ToDateTime(r["Deadline"]) : null,
                                ProjectName = r["ProjectName"].ToString()
                            });
                        }
                    }
                }
            }

            progress?.Report(new ReportProgressInfo { Percentage = 80, StatusMessage = "Analyzing (80%)..." });
            if (simulateSteps) Thread.Sleep(200);
            token.ThrowIfCancellationRequested();

            lock (_syncLock)
            {
                userTasks.Clear();
                userTasks.AddRange(tempTasks);
            }
        }

        private void RenderReportUI()
        {
            List<UserTaskReportItem> snapshot;
            lock (_syncLock)
            {
                snapshot = userTasks.ToList();
            }

            int total = snapshot.Count;
            string userName = string.IsNullOrWhiteSpace(DbHelper.CurrentFullName) ? "My Tasks" : DbHelper.CurrentFullName;
            lblReportsSubtitle.Text = $"{userName} · All projects · {total} {(total == 1 ? "task" : "tasks")} · as of {DateTime.Now:MMM d yyyy}";

            RenderStatusDoughnutChart(snapshot);
            RenderPriorityBars(snapshot);
            RenderOverdueTasks(snapshot);
        }

        private void RenderStatusDoughnutChart(List<UserTaskReportItem> tasks)
        {
            int total = tasks.Count;
            int todoCount = tasks.Count(t => t.Status.Equals("To Do", StringComparison.OrdinalIgnoreCase) || t.Status.Equals("Todo", StringComparison.OrdinalIgnoreCase));
            int doneCount = tasks.Count(t => t.Status.Equals("Done", StringComparison.OrdinalIgnoreCase));
            int progressCount = tasks.Count(t => t.Status.Equals("In Progress", StringComparison.OrdinalIgnoreCase));

            int todoPct = total > 0 ? (int)Math.Round((double)todoCount / total * 100) : 0;
            int donePct = total > 0 ? (int)Math.Round((double)doneCount / total * 100) : 0;
            int progPct = total > 0 ? (int)Math.Round((double)progressCount / total * 100) : 0;

            lblLegendTodo.Text = $"■  To do · {todoCount} ({todoPct}%)";
            label1.Text = $"■  Successful · {doneCount} ({donePct}%)";
            lblLegendProgress.Text = $"■  In progress · {progressCount} ({progPct}%)";

            lblLegendTodo.BringToFront();
            label1.BringToFront();
            lblLegendProgress.BringToFront();
            lblCardStatusTitle.BringToFront();

            Series s = chart1.Series[0];
            s.Points.Clear();

            if (total == 0)
            {
                s.Points.Add(new DataPoint(0D, 1D) { Color = Color.FromArgb(229, 231, 235) });
                return;
            }

            if (todoCount > 0)
                s.Points.Add(new DataPoint(0D, todoCount) { Color = Color.Silver });
            if (doneCount > 0)
                s.Points.Add(new DataPoint(0D, doneCount) { Color = Color.FromArgb(0, 192, 0) });
            if (progressCount > 0)
                s.Points.Add(new DataPoint(0D, progressCount) { Color = Color.FromArgb(47, 111, 237) });
        }

        private void RenderPriorityBars(List<UserTaskReportItem> tasks)
        {
            int urgent = tasks.Count(t => t.Priority.Equals("Urgent", StringComparison.OrdinalIgnoreCase));
            int high = tasks.Count(t => t.Priority.Equals("High", StringComparison.OrdinalIgnoreCase));
            int med = tasks.Count(t => t.Priority.Equals("Medium", StringComparison.OrdinalIgnoreCase));
            int low = tasks.Count(t => t.Priority.Equals("Low", StringComparison.OrdinalIgnoreCase));

            int maxVal = Math.Max(1, new[] { urgent, high, med, low }.Max());
            int baseBottom = 232;
            int maxBarHeight = 148;

            UpdatePriorityBar(pnlBarUrgent, lblValUrgent, urgent, maxVal, baseBottom, maxBarHeight);
            UpdatePriorityBar(pnlBarHigh, lblValHigh, high, maxVal, baseBottom, maxBarHeight);
            UpdatePriorityBar(pnlBarMed, lblValMed, med, maxVal, baseBottom, maxBarHeight);
            UpdatePriorityBar(pnlBarLow, lblValLow, low, maxVal, baseBottom, maxBarHeight);
        }

        private void UpdatePriorityBar(Panel bar, Label valLabel, int count, int maxVal, int baseBottom, int maxBarHeight)
        {
            valLabel.Text = count.ToString();
            int h = count == 0 ? 6 : Math.Max(22, (int)Math.Round((double)count / maxVal * maxBarHeight));
            bar.Height = h;
            bar.Top = baseBottom - h;
            valLabel.Top = bar.Top - valLabel.Height - 4;
        }

        private void RenderOverdueTasks(List<UserTaskReportItem> tasks)
        {
            flpOverdue.SuspendLayout();
            flpOverdue.Controls.Clear();

            var openTasks = tasks.Where(t => !t.Status.Equals("Done", StringComparison.OrdinalIgnoreCase)).ToList();
            var overdueTasks = openTasks
                .Where(t => t.Deadline.HasValue && t.Deadline.Value.Date < DateTime.Today)
                .OrderBy(t => t.Deadline.Value)
                .ToList();

            lblOverdueFooter.Text = $"{overdueTasks.Count} of {openTasks.Count} open tasks are past their deadline";

            if (overdueTasks.Count == 0)
            {
                Label lblNone = new Label
                {
                    Text = "No overdue tasks! All your tasks are on track.",
                    Font = new Font("Segoe UI", 10F, FontStyle.Regular),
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
                        Size = new Size(rowW, 45),
                        Margin = new Padding(0, 0, 0, 10)
                    };

                    Label lblName = new Label
                    {
                        Text = task.Title,
                        Font = new Font("Segoe UI Semibold", 9.5F, FontStyle.Bold),
                        ForeColor = Color.FromArgb(17, 24, 39),
                        Location = new Point(14, 10),
                        Size = new Size(Math.Max(220, rowW - 380), 25),
                        AutoEllipsis = true
                    };

                    Label lblProj = new Label
                    {
                        Text = task.ProjectName,
                        Font = new Font("Segoe UI", 9F, FontStyle.Regular),
                        ForeColor = Color.FromArgb(107, 114, 128),
                        Location = new Point(rowW - 350, 10),
                        Size = new Size(220, 25),
                        AutoEllipsis = true
                    };

                    Label lblDate = new Label
                    {
                        Text = task.Deadline.Value.ToString("MMM dd"),
                        Font = new Font("Segoe UI Semibold", 9.5F, FontStyle.Bold),
                        ForeColor = Color.FromArgb(220, 38, 38),
                        Location = new Point(rowW - 105, 10),
                        Size = new Size(90, 25),
                        TextAlign = ContentAlignment.MiddleRight
                    };

                    row.Controls.Add(lblName);
                    row.Controls.Add(lblProj);
                    row.Controls.Add(lblDate);
                    flpOverdue.Controls.Add(row);
                }
            }

            flpOverdue.ResumeLayout();
        }

        private async Task ExportReportFileAsync(string ext)
        {
            using (SaveFileDialog sfd = new SaveFileDialog())
            {
                sfd.Filter = ext == "csv" ? "CSV File (*.csv)|*.csv" : "Excel File (*.xls)|*.xls";
                sfd.FileName = $"My_Tasks_Report_{DateTime.Now:yyyyMMdd}.{ext}";

                if (sfd.ShowDialog() == DialogResult.OK)
                {
                    string filePath = sfd.FileName;
                    SetControlsBusyState(true, showProgressUi: true);
                    UpdateStatusSafely(30, "Exporting...", Color.FromArgb(47, 111, 237));

                    try
                    {
                        await Task.Run(() =>
                        {
                            List<UserTaskReportItem> snapshot;
                            lock (_syncLock)
                            {
                                snapshot = userTasks.ToList();
                            }

                            StringBuilder sb = new StringBuilder();
                            sb.AppendLine($"User Tasks Report: {DbHelper.CurrentFullName}");
                            sb.AppendLine($"Generated On: {DateTime.Now:yyyy-MM-dd HH:mm}");
                            sb.AppendLine();
                            sb.AppendLine("Task ID,Title,Project,Status,Priority,Deadline");

                            foreach (var t in snapshot)
                            {
                                string dl = t.Deadline.HasValue ? t.Deadline.Value.ToString("yyyy-MM-dd") : "None";
                                string safeTitle = $"\"{t.Title.Replace("\"", "\"\"")}\"";
                                string safeProj = $"\"{t.ProjectName.Replace("\"", "\"\"")}\"";
                                sb.AppendLine($"{t.TaskID},{safeTitle},{safeProj},{t.Status},{t.Priority},{dl}");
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
                pd.DocumentName = "User_Tasks_Report";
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

        private void ReportForm_Load(object sender, EventArgs e)
        {
            if (!this.TopLevel)
            {
                plnReport.Dock = DockStyle.Fill;
            }
            LayoutHeaderAndCards(_isBusy);
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            _cts?.Cancel();
            _cts?.Dispose();
            base.OnFormClosing(e);
        }

        private void chart1_Click(object sender, EventArgs e) { }
        private void pnlBarUrgent_Paint(object sender, PaintEventArgs e) { }
        private void btnyou_Click(object sender, EventArgs e) { }
        private void label1_Click(object sender, EventArgs e) { }
    }
}