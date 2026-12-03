using Microsoft.Data.SqlClient;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Printing;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Forms;
using System.Windows.Forms.DataVisualization.Charting;

namespace Task_Mangement
{
    public partial class ReportProjectTeam : Form
    {
        private readonly int projectId;
        private string projectName = "Project";
        private List<TaskReportItem> projectTasks = new List<TaskReportItem>();
        private List<MemberProgressItem> memberProgress = new List<MemberProgressItem>();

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

        public ReportProjectTeam() : this(0) { }

        public ReportProjectTeam(int projectId)
        {
            this.projectId = projectId;
            InitializeComponent();
            SetupDynamicContainers();
            WireExportButtons();
            LoadReportData();
        }

        private void SetupDynamicContainers()
        {
            this.StartPosition = FormStartPosition.CenterParent;
            this.WindowState = FormWindowState.Maximized;
            plnReport.AutoScroll = true;

            // تكبير ارتفاع الكارتين اللي تحت وتثبيت جملة عدد المهام المتأخرة في الأسفل
            panel1.Height = 335;
            pnlCardCompleted.Height = 335;
            label1.Top = panel1.Height - 30;

            // 1. تجهيز حاوية ديناميكية للمهام المتأخرة (panel1)
            panel3.Visible = false;
            panel2.Visible = false;

            flpOverdue = new FlowLayoutPanel
            {
                Location = new Point(16, 52),
                Size = new Size(panel1.Width - 32, panel1.Height - 92),
                AutoScroll = true,
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false,
                BackColor = Color.White
            };
            panel1.Controls.Add(flpOverdue);

            // 2. تجهيز حاوية ديناميكية لإنجاز الأعضاء (pnlCardCompleted)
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
            btnExportCsv.Click += (s, e) => ExportReportFile("csv");
            btnExportExcel.Click += (s, e) => ExportReportFile("xls");
            btnExportPdf.Click += (s, e) => ExportToPdfPrint();
        }

        private void LoadReportData()
        {
            int targetProjectId = projectId;
            projectTasks.Clear();
            memberProgress.Clear();

            try
            {
                using (SqlConnection conn = DbHelper.GetConnection())
                {
                    conn.Open();

                    // لو اتفتح من غير ID صريح، هات أول مشروع للمستخدم الحالي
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

                    if (targetProjectId == 0) return;

                    // 1. اسم المشروع
                    using (SqlCommand pCmd = new SqlCommand("SELECT ProjectName FROM Projects WHERE ProjectID = @PID", conn))
                    {
                        pCmd.Parameters.AddWithValue("@PID", targetProjectId);
                        object res = pCmd.ExecuteScalar();
                        if (res != null) projectName = res.ToString();
                    }

                    // 2. جلب كل مهام المشروع مع اسم الشخص المكلف
                    string tasksSql = @"
                        SELECT T.TaskID, T.Title, ISNULL(T.Status, 'To Do') AS Status,
                               ISNULL(T.Priority, 'Medium') AS Priority, T.Deadline,
                               ISNULL(U.FullName, 'Unassigned') AS AssigneeName
                        FROM Tasks T
                        LEFT JOIN Users U ON T.AssignedTo = U.UserID
                        WHERE T.ProjectID = @PID
                        ORDER BY T.Deadline ASC";

                    using (SqlCommand tCmd = new SqlCommand(tasksSql, conn))
                    {
                        tCmd.Parameters.AddWithValue("@PID", targetProjectId);
                        using (SqlDataReader r = tCmd.ExecuteReader())
                        {
                            while (r.Read())
                            {
                                projectTasks.Add(new TaskReportItem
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
                    }

                    // 3. جلب إحصائيات إنجاز كل عضو في المشروع
                    string membersSql = @"
                        SELECT U.FullName,
                               (SELECT COUNT(*) FROM Tasks T WHERE T.ProjectID = @PID AND T.AssignedTo = U.UserID AND LOWER(T.Status) = 'done') AS CompletedCount,
                               (SELECT COUNT(*) FROM Tasks T WHERE T.ProjectID = @PID AND T.AssignedTo = U.UserID) AS TotalAssigned
                        FROM Users U
                        WHERE U.UserID IN (
                            SELECT OwnerID FROM Projects WHERE ProjectID = @PID
                            UNION
                            SELECT UserID FROM ProjectMembers WHERE ProjectID = @PID
                        )
                        ORDER BY CompletedCount DESC, U.FullName ASC";

                    using (SqlCommand mCmd = new SqlCommand(membersSql, conn))
                    {
                        mCmd.Parameters.AddWithValue("@PID", targetProjectId);
                        using (SqlDataReader r = mCmd.ExecuteReader())
                        {
                            while (r.Read())
                            {
                                memberProgress.Add(new MemberProgressItem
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
            catch (SqlException ex)
            {
                MessageBox.Show("Error loading project report: " + ex.Message, "Database Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }

            RenderAllChartsAndCards();
        }

        private void RenderAllChartsAndCards()
        {
            int total = projectTasks.Count;
            lblReportsSubtitle.Text = $"{projectName} · {total} {(total == 1 ? "task" : "tasks")} · as of {DateTime.Now:MMM d yyyy}";

            RenderStatusDoughnutChart();
            RenderPriorityBars();
            RenderOverdueTasks();
            RenderCompletedPerPerson();
        }

        // الكارت 1: Tasks by status (Doughnut Chart + Legends)
        private void RenderStatusDoughnutChart()
        {
            int total = projectTasks.Count;
            int todoCount = projectTasks.Count(t => t.Status.Equals("To Do", StringComparison.OrdinalIgnoreCase) || t.Status.Equals("Todo", StringComparison.OrdinalIgnoreCase));
            int progressCount = projectTasks.Count(t => t.Status.Equals("In Progress", StringComparison.OrdinalIgnoreCase));
            int doneCount = projectTasks.Count(t => t.Status.Equals("Done", StringComparison.OrdinalIgnoreCase));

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

        // الكارت 2: Tasks by priority (4 أعمدة ديناميكية الارتفاع)
        private void RenderPriorityBars()
        {
            int urgent = projectTasks.Count(t => t.Priority.Equals("Urgent", StringComparison.OrdinalIgnoreCase));
            int high = projectTasks.Count(t => t.Priority.Equals("High", StringComparison.OrdinalIgnoreCase));
            int med = projectTasks.Count(t => t.Priority.Equals("Medium", StringComparison.OrdinalIgnoreCase));
            int low = projectTasks.Count(t => t.Priority.Equals("Low", StringComparison.OrdinalIgnoreCase));

            lblTagUrgent.Top = 238;
            lblTagHigh.Top = 238;
            lblTagMed.Top = 238;
            lblTagLow.Top = 238;

            int maxVal = Math.Max(1, new[] { urgent, high, med, low }.Max());
            int baseBottom = 232;
            int maxBarHeight = 155;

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

        // الكارت 3: Overdue tasks
        private void RenderOverdueTasks()
        {
            flpOverdue.SuspendLayout();
            flpOverdue.Controls.Clear();

            var openTasks = projectTasks.Where(t => !t.Status.Equals("Done", StringComparison.OrdinalIgnoreCase)).ToList();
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

        // الكارت 4: Completed tasks per person
        private void RenderCompletedPerPerson()
        {
            flpMemberProgress.SuspendLayout();
            flpMemberProgress.Controls.Clear();

            int maxCompleted = Math.Max(1, memberProgress.Any() ? memberProgress.Max(m => m.CompletedCount) : 1);
            int rowW = flpMemberProgress.ClientSize.Width - 22;

            foreach (var m in memberProgress)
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

        // تصدير التقرير CSV أو Excel
        private void ExportReportFile(string ext)
        {
            using (SaveFileDialog sfd = new SaveFileDialog())
            {
                sfd.Filter = ext == "csv" ? "CSV File (*.csv)|*.csv" : "Excel File (*.xls)|*.xls";
                sfd.FileName = $"{projectName}_Report_{DateTime.Now:yyyyMMdd}.{ext}";

                if (sfd.ShowDialog() == DialogResult.OK)
                {
                    StringBuilder sb = new StringBuilder();
                    sb.AppendLine($"Project Report: {projectName}");
                    sb.AppendLine($"Generated On: {DateTime.Now:yyyy-MM-dd HH:mm}");
                    sb.AppendLine();
                    sb.AppendLine("Task ID,Title,Status,Priority,Assigned To,Deadline");

                    foreach (var t in projectTasks)
                    {
                        string dl = t.Deadline.HasValue ? t.Deadline.Value.ToString("yyyy-MM-dd") : "None";
                        string safeTitle = $"\"{t.Title.Replace("\"", "\"\"")}\"";
                        sb.AppendLine($"{t.TaskID},{safeTitle},{t.Status},{t.Priority},{t.AssigneeName},{dl}");
                    }

                    File.WriteAllText(sfd.FileName, sb.ToString(), Encoding.UTF8);
                    MessageBox.Show("Report exported successfully!", "Export Complete", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
            }
        }

        // طباعة التقرير / حفظه كـ PDF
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
            this.Close();
        }

        private void ReportProjectTeam_Load(object sender, EventArgs e) { }
    }
}