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
    public partial class ReportForm : Form
    {
        private List<UserTaskReportItem> userTasks = new List<UserTaskReportItem>();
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

        public ReportForm()
        {
            InitializeComponent();
            SetupDynamicLayout();
            WireExportButtons();
            LoadUserReportData();
        }

        private void SetupDynamicLayout()
        {
            plnReport.AutoScroll = true;

            // تكبير ارتفاع كارت Overdue tasks العريض وتثبيت الفوتر في أسفله
            pnlCardOverdue.Height = 325;
            lblOverdueFooter.Top = pnlCardOverdue.Height - 30;

            // إخفاء الصفوف الثابتة في الـ Designer واستبدالها بحاوية ديناميكية قابلة للسكرول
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

        private void WireExportButtons()
        {
            btnExportCsv.Click += (s, e) => ExportReportFile("csv");
            btnExportExcel.Click += (s, e) => ExportReportFile("xls");
            btnExportPdf.Click += (s, e) => ExportToPdfPrint();
        }

        public void LoadUserReportData()
        {
            userTasks.Clear();

            try
            {
                using (SqlConnection conn = DbHelper.GetConnection())
                {
                    // جلب كل مهام المستخدم الحالي (الشخصية + مهام المشاريع المكلف بها أو التي أنشأها)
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
                                userTasks.Add(new UserTaskReportItem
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
            }
            catch (SqlException ex)
            {
                MessageBox.Show("Error loading user report: " + ex.Message, "Database Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }

            RenderReportUI();
        }

        private void RenderReportUI()
        {
            int total = userTasks.Count;
            string userName = string.IsNullOrWhiteSpace(DbHelper.CurrentFullName) ? "My Tasks" : DbHelper.CurrentFullName;
            lblReportsSubtitle.Text = $"{userName} · All projects · {total} {(total == 1 ? "task" : "tasks")} · as of {DateTime.Now:MMM d yyyy}";

            RenderStatusDoughnutChart();
            RenderPriorityBars();
            RenderOverdueTasks();
        }

        // 1. كارت Tasks by status (Doughnut Chart)
        private void RenderStatusDoughnutChart()
        {
            int total = userTasks.Count;
            int todoCount = userTasks.Count(t => t.Status.Equals("To Do", StringComparison.OrdinalIgnoreCase) || t.Status.Equals("Todo", StringComparison.OrdinalIgnoreCase));
            int doneCount = userTasks.Count(t => t.Status.Equals("Done", StringComparison.OrdinalIgnoreCase));
            int progressCount = userTasks.Count(t => t.Status.Equals("In Progress", StringComparison.OrdinalIgnoreCase));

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

        // 2. كارت Tasks by priority (4 أعمدة)
        private void RenderPriorityBars()
        {
            int urgent = userTasks.Count(t => t.Priority.Equals("Urgent", StringComparison.OrdinalIgnoreCase));
            int high = userTasks.Count(t => t.Priority.Equals("High", StringComparison.OrdinalIgnoreCase));
            int med = userTasks.Count(t => t.Priority.Equals("Medium", StringComparison.OrdinalIgnoreCase));
            int low = userTasks.Count(t => t.Priority.Equals("Low", StringComparison.OrdinalIgnoreCase));

            lblTagUrgent.Top = 238;
            lblTagHigh.Top = 238;
            lblTagMed.Top = 238;
            lblTagLow.Top = 238;

            int maxVal = Math.Max(1, new[] { urgent, high, med, low }.Max());
            int baseBottom = 232;
            int maxBarHeight = 155;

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

        // 3. كارت Overdue tasks العريض
        private void RenderOverdueTasks()
        {
            flpOverdue.SuspendLayout();
            flpOverdue.Controls.Clear();

            var openTasks = userTasks.Where(t => !t.Status.Equals("Done", StringComparison.OrdinalIgnoreCase)).ToList();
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
                        Size = new Size(460, 25),
                        AutoEllipsis = true
                    };

                    Label lblProj = new Label
                    {
                        Text = task.ProjectName,
                        Font = new Font("Segoe UI", 9F, FontStyle.Regular),
                        ForeColor = Color.FromArgb(107, 114, 128),
                        Location = new Point(500, 10),
                        Size = new Size(250, 25),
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

        // تصدير التقرير CSV أو Excel
        private void ExportReportFile(string ext)
        {
            using (SaveFileDialog sfd = new SaveFileDialog())
            {
                sfd.Filter = ext == "csv" ? "CSV File (*.csv)|*.csv" : "Excel File (*.xls)|*.xls";
                sfd.FileName = $"My_Tasks_Report_{DateTime.Now:yyyyMMdd}.{ext}";

                if (sfd.ShowDialog() == DialogResult.OK)
                {
                    StringBuilder sb = new StringBuilder();
                    sb.AppendLine($"User Tasks Report: {DbHelper.CurrentFullName}");
                    sb.AppendLine($"Generated On: {DateTime.Now:yyyy-MM-dd HH:mm}");
                    sb.AppendLine();
                    sb.AppendLine("Task ID,Title,Project,Status,Priority,Deadline");

                    foreach (var t in userTasks)
                    {
                        string dl = t.Deadline.HasValue ? t.Deadline.Value.ToString("yyyy-MM-dd") : "None";
                        string safeTitle = $"\"{t.Title.Replace("\"", "\"\"")}\"";
                        string safeProj = $"\"{t.ProjectName.Replace("\"", "\"\"")}\"";
                        sb.AppendLine($"{t.TaskID},{safeTitle},{safeProj},{t.Status},{t.Priority},{dl}");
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
        }

        private void chart1_Click(object sender, EventArgs e) { }
        private void pnlBarUrgent_Paint(object sender, PaintEventArgs e) { }
        private void btnyou_Click(object sender, EventArgs e) { }
        private void label1_Click(object sender, EventArgs e) { }
    }
}