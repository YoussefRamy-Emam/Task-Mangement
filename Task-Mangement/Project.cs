using Microsoft.Data.SqlClient;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Task_Mangement
{
    public partial class Project : Form
    {
        private FlowLayoutPanel flpProjectsList;
        private int selectedProjectId = 0;

        private readonly List<ProjectSummaryItem> _cachedProjects = new List<ProjectSummaryItem>();
        private readonly object _syncLock = new object();

        private CancellationTokenSource _loadCts;
        private CancellationTokenSource _teamCts;
        private bool _isLoadingProjects = false;
        private EventHandler<NetworkPacketEventArgs> _projectTcpHandler;

        private Button btnCancelLoad;
        private ProgressBar pbAsyncLoad;
        private Label lblAsyncStatus;

        private class ProjectSummaryItem
        {
            public int ProjectID { get; set; }
            public string ProjectName { get; set; }
            public string Description { get; set; }
            public int OwnerID { get; set; }
            public string OwnerUsername { get; set; }
            public int TotalTasks { get; set; }
            public int DoneTasks { get; set; }
            public int MembersCount { get; set; }
            public DateTime? NextDeadline { get; set; }
        }

        private class ProjectMemberItem
        {
            public string FullName { get; set; }
            public string Email { get; set; }
            public bool IsOnline { get; set; }
        }

        private class LoadProgressInfo
        {
            public int Percentage { get; set; }
            public string Message { get; set; }
        }

        public Project()
        {
            InitializeComponent();
            lblDate.Text = DateTime.Now.ToString("dddd, MMM d yyyy");
            SetupDynamicProjectsLayout();
            SetupMultithreadingControls();
            SetupRealtimeNetworkSync();
            FixResponsiveLayout(showProgressUi: false);
            plnProject.Resize += (s, e) => FixResponsiveLayout(_isLoadingProjects && pbAsyncLoad.Visible);

            _ = LoadProjectsDataAsync(showProgressUi: false);
        }

        private void SetupRealtimeNetworkSync()
        {
            _projectTcpHandler = (s, pkt) =>
            {
                if (plnProject == null || plnProject.IsDisposed || !plnProject.IsHandleCreated) return;

                plnProject.BeginInvoke(new Action(async () =>
                {
                    if (plnProject.IsDisposed) return;
                    await LoadProjectsDataAsync(showProgressUi: false);
                }));
            };

            NetworkClientManager.MessageReceived += _projectTcpHandler;
            plnProject.Disposed += (s, e) => NetworkClientManager.MessageReceived -= _projectTcpHandler;
        }

        private void SetupDynamicProjectsLayout()
        {
            panel1.Visible = false;

            flpProjectsList = new FlowLayoutPanel
            {
                Location = new Point(21, 99),
                Size = new Size(575, 620),
                AutoScroll = true,
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false,
                BackColor = Color.Transparent
            };
            plnProject.Controls.Add(flpProjectsList);

            panel2.BorderStyle = BorderStyle.FixedSingle;
        }

        private void SetupMultithreadingControls()
        {
            btnCancelLoad = new Button
            {
                Text = "Cancel",
                Size = new Size(78, 43),
                Top = 23,
                BackColor = Color.FromArgb(220, 38, 38),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 9.5F, FontStyle.Bold),
                Cursor = Cursors.Hand,
                Visible = false
            };
            btnCancelLoad.FlatAppearance.BorderSize = 0;
            btnCancelLoad.Click += (s, e) =>
            {
                if (_loadCts != null && !_loadCts.IsCancellationRequested)
                {
                    UpdateStatusSafely(pbAsyncLoad.Value, "Cancelling...", Color.FromArgb(217, 119, 6));
                    _loadCts.Cancel();
                }
            };

            pbAsyncLoad = new ProgressBar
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
                Size = new Size(145, 20),
                Font = new Font("Segoe UI Semibold", 8.8F, FontStyle.Bold),
                ForeColor = Color.FromArgb(47, 111, 237),
                TextAlign = ContentAlignment.MiddleRight,
                Visible = false
            };

            plnProject.Controls.Add(btnCancelLoad);
            plnProject.Controls.Add(pbAsyncLoad);
            plnProject.Controls.Add(lblAsyncStatus);
        }

        private void FixResponsiveLayout(bool showProgressUi = false)
        {
            int margin = 21;
            int gap = 20;
            int totalW = plnProject.ClientSize.Width;
            int totalH = plnProject.ClientSize.Height;
            if (totalW <= 600 || totalH <= 300) return;

            int rightCursor = totalW - margin;

            btnNewProject.AutoSize = false;
            btnNewProject.Size = new Size(144, 43);
            btnNewProject.Top = 23;
            rightCursor -= btnNewProject.Width;
            btnNewProject.Left = rightCursor;
            rightCursor -= 8;

            if (btnCancelLoad != null)
            {
                btnCancelLoad.Visible = showProgressUi;
                if (showProgressUi)
                {
                    rightCursor -= btnCancelLoad.Width;
                    btnCancelLoad.Left = rightCursor;
                    rightCursor -= 10;
                }
            }

            if (pbAsyncLoad != null && lblAsyncStatus != null)
            {
                pbAsyncLoad.Visible = showProgressUi;
                lblAsyncStatus.Visible = showProgressUi;
                if (showProgressUi)
                {
                    lblAsyncStatus.Location = new Point(rightCursor - lblAsyncStatus.Width, 23);
                    pbAsyncLoad.Location = new Point(rightCursor - pbAsyncLoad.Width, 47);
                }
            }

            int leftWidth = (int)((totalW - (margin * 2) - gap) * 0.54);
            int rightWidth = totalW - (margin * 2) - gap - leftWidth;

            flpProjectsList.Location = new Point(margin, 99);
            flpProjectsList.Size = new Size(leftWidth, totalH - 120);

            foreach (Control c in flpProjectsList.Controls)
            {
                if (c is Panel card)
                {
                    card.Width = leftWidth - 22;
                    LayoutCardInnerControls(card);
                }
            }

            panel2.Location = new Point(margin + leftWidth + gap, 99);
            panel2.Size = new Size(rightWidth, totalH - 120);
        }

        private void UpdateStatusSafely(int percentage, string message, Color? color = null)
        {
            if (this.IsDisposed || !this.IsHandleCreated) return;

            if (this.InvokeRequired)
            {
                this.Invoke(new Action(() => UpdateStatusSafely(percentage, message, color)));
                return;
            }

            pbAsyncLoad.Value = Math.Min(100, Math.Max(0, percentage));
            lblAsyncStatus.Text = message;
            if (color.HasValue)
                lblAsyncStatus.ForeColor = color.Value;
        }

        private void SetLoadingUiState(bool loading, bool showProgressUi)
        {
            _isLoadingProjects = loading;
            btnNewProject.Enabled = !loading;
            FixResponsiveLayout(showProgressUi: loading && showProgressUi);
        }

        public async void LoadProjectsData()
        {
            await LoadProjectsDataAsync(showProgressUi: false);
        }

        private async Task LoadProjectsDataAsync(bool showProgressUi)
        {
            if (_isLoadingProjects) return;

            _loadCts?.Dispose();
            _loadCts = new CancellationTokenSource();
            CancellationToken token = _loadCts.Token;

            SetLoadingUiState(true, showProgressUi);
            if (showProgressUi)
                UpdateStatusSafely(20, "Loading projects (20%)...", Color.FromArgb(47, 111, 237));

            IProgress<LoadProgressInfo> progress = new Progress<LoadProgressInfo>(info =>
            {
                if (showProgressUi)
                    UpdateStatusSafely(info.Percentage, info.Message, Color.FromArgb(47, 111, 237));
            });

            try
            {
                await Task.Run(() => FetchProjectsWorker(progress, token, simulateSteps: showProgressUi), token);

                if (token.IsCancellationRequested || this.IsDisposed) return;

                await RenderProjectsCardsAsync(showProgressUi);

                if (showProgressUi)
                {
                    UpdateStatusSafely(100, "Updated (100%)", Color.FromArgb(22, 163, 74));
                    await Task.Delay(400);
                }
            }
            catch (OperationCanceledException)
            {
                MessageBox.Show("Projects update was cancelled.", "Cancelled", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            catch (SqlException ex)
            {
                MessageBox.Show("Error loading projects: " + ex.Message, "Database Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                SetLoadingUiState(false, false);
            }
        }

        private void FetchProjectsWorker(IProgress<LoadProgressInfo> progress, CancellationToken token, bool simulateSteps)
        {
            token.ThrowIfCancellationRequested();
            var fetched = new List<ProjectSummaryItem>();

            progress?.Report(new LoadProgressInfo { Percentage = 45, Message = "Querying DB (45%)..." });
            if (simulateSteps) Thread.Sleep(200);
            token.ThrowIfCancellationRequested();

            using (SqlConnection conn = DbHelper.GetConnection())
            {
                string query = @"
                    SELECT DISTINCT
                        P.ProjectID,
                        P.ProjectName,
                        ISNULL(P.Description, '') AS Description,
                        P.OwnerID,
                        U.Username AS OwnerUsername,
                        (SELECT COUNT(*) FROM Tasks T WHERE T.ProjectID = P.ProjectID) AS TotalTasks,
                        (SELECT COUNT(*) FROM Tasks T WHERE T.ProjectID = P.ProjectID AND LOWER(T.Status) = 'done') AS DoneTasks,
                        (SELECT COUNT(*) FROM (
                            SELECT OwnerID AS UID FROM Projects WHERE ProjectID = P.ProjectID
                            UNION
                            SELECT UserID AS UID FROM ProjectMembers WHERE ProjectID = P.ProjectID
                        ) M) AS MembersCount,
                        (SELECT MIN(T.Deadline) FROM Tasks T WHERE T.ProjectID = P.ProjectID AND LOWER(T.Status) <> 'done') AS NextDeadline
                    FROM Projects P
                    INNER JOIN Users U ON P.OwnerID = U.UserID
                    LEFT JOIN ProjectMembers PM ON P.ProjectID = PM.ProjectID
                    WHERE P.OwnerID = @UserID OR PM.UserID = @UserID
                    ORDER BY P.ProjectID DESC";

                using (SqlCommand cmd = new SqlCommand(query, conn))
                {
                    cmd.Parameters.AddWithValue("@UserID", DbHelper.CurrentUserID);
                    conn.Open();

                    using (SqlDataReader r = cmd.ExecuteReader())
                    {
                        while (r.Read())
                        {
                            token.ThrowIfCancellationRequested();
                            fetched.Add(new ProjectSummaryItem
                            {
                                ProjectID = Convert.ToInt32(r["ProjectID"]),
                                ProjectName = r["ProjectName"].ToString(),
                                Description = r["Description"].ToString(),
                                OwnerID = Convert.ToInt32(r["OwnerID"]),
                                OwnerUsername = r["OwnerUsername"].ToString(),
                                TotalTasks = Convert.ToInt32(r["TotalTasks"]),
                                DoneTasks = Convert.ToInt32(r["DoneTasks"]),
                                MembersCount = Convert.ToInt32(r["MembersCount"]),
                                NextDeadline = r["NextDeadline"] != DBNull.Value
                                    ? (DateTime?)Convert.ToDateTime(r["NextDeadline"])
                                    : null
                            });
                        }
                    }
                }
            }

            progress?.Report(new LoadProgressInfo { Percentage = 85, Message = "Building view (85%)..." });
            if (simulateSteps) Thread.Sleep(150);
            token.ThrowIfCancellationRequested();

            lock (_syncLock)
            {
                _cachedProjects.Clear();
                _cachedProjects.AddRange(fetched);
            }
        }

        private async Task RenderProjectsCardsAsync(bool showProgressUi)
        {
            List<ProjectSummaryItem> snapshot;
            lock (_syncLock)
            {
                snapshot = _cachedProjects.ToList();
            }

            flpProjectsList.SuspendLayout();
            flpProjectsList.Controls.Clear();

            int firstProjectId = 0;
            bool selectedStillExists = false;

            foreach (var p in snapshot)
            {
                if (firstProjectId == 0) firstProjectId = p.ProjectID;
                if (p.ProjectID == selectedProjectId) selectedStillExists = true;

                Panel card = CreateProjectCard(
                    p.ProjectID, p.ProjectName, p.Description,
                    p.OwnerID, p.OwnerUsername, p.TotalTasks,
                    p.DoneTasks, p.MembersCount, p.NextDeadline);
                flpProjectsList.Controls.Add(card);
            }

            flpProjectsList.ResumeLayout();

            if (flpProjectsList.Controls.Count == 0)
            {
                selectedProjectId = 0;
                Label emptyLbl = new Label
                {
                    Text = "No projects yet. Click \"+ New Project\" to create one.",
                    Font = new Font("Segoe UI", 11F, FontStyle.Regular),
                    ForeColor = Color.FromArgb(100, 116, 139),
                    AutoSize = true,
                    Margin = new Padding(6, 20, 0, 0)
                };
                flpProjectsList.Controls.Add(emptyLbl);
                ClearTeamPanel();
            }
            else
            {
                int targetId = selectedStillExists ? selectedProjectId : firstProjectId;
                await SelectProjectAsync(targetId);
            }
        }

        private Panel CreateProjectCard(int projId, string name, string desc, int ownerId, string owner, int totalTasks, int doneTasks, int membersCount, DateTime? nextDeadline)
        {
            int percent = totalTasks > 0 ? (int)Math.Round((double)doneTasks / totalTasks * 100) : 0;
            int cardWidth = Math.Max(480, flpProjectsList.Width - 22);
            bool isOwner = (ownerId == DbHelper.CurrentUserID);

            Panel card = new Panel
            {
                Name = "projCard_" + projId,
                Tag = projId,
                BackColor = Color.White,
                BorderStyle = BorderStyle.FixedSingle,
                Size = new Size(cardWidth, 205),
                Margin = new Padding(0, 0, 0, 14),
                Cursor = Cursors.Hand
            };

            Label lblName = new Label
            {
                Name = "lblName",
                Text = name,
                Font = new Font("Segoe UI", 18F, FontStyle.Bold),
                ForeColor = Color.FromArgb(27, 37, 64),
                Location = new Point(14, 12),
                AutoSize = true
            };

            Label lblOwner = new Label
            {
                Name = "lblOwner",
                Text = "Owner: " + owner,
                Font = new Font("Segoe UI Semibold", 9.5F, FontStyle.Bold),
                ForeColor = Color.FromArgb(71, 85, 105),
                BackColor = Color.FromArgb(241, 245, 249),
                Padding = new Padding(8, 3, 8, 3),
                AutoSize = true,
                Top = 18
            };

            Label lblDesc = new Label
            {
                Name = "lblDesc",
                Text = string.IsNullOrWhiteSpace(desc) ? "No description provided." : desc,
                Font = new Font("Segoe UI", 9.8F, FontStyle.Regular),
                ForeColor = Color.FromArgb(100, 116, 139),
                Location = new Point(16, 55),
                Size = new Size(cardWidth - 32, 26),
                AutoEllipsis = true
            };

            ProgressBar pb = new ProgressBar
            {
                Name = "pbProj",
                Location = new Point(16, 98),
                Size = new Size(cardWidth - 95, 16),
                Value = Math.Min(100, Math.Max(0, percent))
            };

            Label lblPct = new Label
            {
                Name = "lblPct",
                Text = percent + "%",
                Font = new Font("Segoe UI Semibold", 13F, FontStyle.Bold),
                ForeColor = Color.FromArgb(15, 23, 42),
                AutoSize = true,
                Top = 92
            };

            string deadlineStr = nextDeadline.HasValue ? nextDeadline.Value.ToString("MMM dd") : "None";
            Label lblMeta = new Label
            {
                Name = "lblMeta",
                Text = $"{totalTasks} task · {membersCount} member · Next deadline: {deadlineStr}",
                Font = new Font("Segoe UI Semibold", 9.2F, FontStyle.Bold),
                ForeColor = Color.FromArgb(71, 85, 105),
                Location = new Point(16, 147),
                AutoSize = true
            };

            Button btnCardEdit = new Button
            {
                Name = "btnCardEdit",
                Text = "Edit",
                Size = new Size(68, 36),
                Top = 138,
                BackColor = Color.FromArgb(47, 111, 237),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 9.5F, FontStyle.Bold),
                Cursor = Cursors.Hand
            };
            btnCardEdit.FlatAppearance.BorderSize = 0;
            btnCardEdit.Click += async (s, e) =>
            {
                await SelectProjectAsync(projId);
                TeamMember teamMemberForm = new TeamMember(projId);
                teamMemberForm.ShowDialog();
                await LoadProjectsDataAsync(showProgressUi: false);
                await NetworkClientManager.SendEventAsync("PROJECT_ADDED", 0, "Project Updated", $"Team or details updated for \"{name}\"");
            };

            Button btnCardReport = new Button
            {
                Name = "btnCardReport",
                Text = "Report",
                Size = new Size(76, 36),
                Top = 138,
                BackColor = Color.FromArgb(47, 111, 237),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 9.5F, FontStyle.Bold),
                Cursor = Cursors.Hand
            };
            btnCardReport.FlatAppearance.BorderSize = 0;
            btnCardReport.Click += async (s, e) =>
            {
                await SelectProjectAsync(projId);
                ReportProjectTeam reportProjectForm = new ReportProjectTeam(projId);
                reportProjectForm.ShowDialog();
            };

            Button btnCardDelete = new Button
            {
                Name = "btnCardDelete",
                Text = "Delete",
                Size = new Size(74, 36),
                Top = 138,
                BackColor = Color.FromArgb(220, 38, 38),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 9.5F, FontStyle.Bold),
                Cursor = Cursors.Hand,
                Visible = isOwner
            };
            btnCardDelete.FlatAppearance.BorderSize = 0;
            btnCardDelete.Click += async (s, e) => await DeleteProjectWithAllTasksAsync(projId, name, btnCardDelete);

            card.Controls.Add(lblName);
            card.Controls.Add(lblOwner);
            card.Controls.Add(lblDesc);
            card.Controls.Add(pb);
            card.Controls.Add(lblPct);
            card.Controls.Add(lblMeta);
            card.Controls.Add(btnCardEdit);
            card.Controls.Add(btnCardReport);
            card.Controls.Add(btnCardDelete);

            EventHandler selectHandler = async (s, e) => await SelectProjectAsync(projId);
            card.Click += selectHandler;
            lblName.Click += selectHandler;
            lblDesc.Click += selectHandler;
            lblMeta.Click += selectHandler;
            lblOwner.Click += selectHandler;

            LayoutCardInnerControls(card);
            return card;
        }

        private void LayoutCardInnerControls(Panel card)
        {
            int w = card.Width;
            Control owner = card.Controls["lblOwner"];
            Control desc = card.Controls["lblDesc"];
            Control pb = card.Controls["pbProj"];
            Control pct = card.Controls["lblPct"];
            Control btnEditCtrl = card.Controls["btnCardEdit"];
            Control btnRepCtrl = card.Controls["btnCardReport"];
            Control btnDelCtrl = card.Controls["btnCardDelete"];

            if (owner != null) owner.Left = w - owner.Width - 16;
            if (desc != null) desc.Width = w - 32;
            if (pb != null) pb.Width = w - 95;
            if (pct != null) pct.Left = w - pct.Width - 16;

            int rightEdge = w - 16;
            if (btnDelCtrl != null && btnDelCtrl.Visible)
            {
                btnDelCtrl.Left = rightEdge - btnDelCtrl.Width;
                rightEdge = btnDelCtrl.Left - 6;
            }
            if (btnRepCtrl != null)
            {
                btnRepCtrl.Left = rightEdge - btnRepCtrl.Width;
                rightEdge = btnRepCtrl.Left - 6;
            }
            if (btnEditCtrl != null)
            {
                btnEditCtrl.Left = rightEdge - btnEditCtrl.Width;
            }
        }

        private async Task DeleteProjectWithAllTasksAsync(int projId, string projName, Button triggerBtn)
        {
            DialogResult confirm = MessageBox.Show(
                $"Are you sure you want to delete project \"{projName}\"?\n\nThis will permanently delete ALL tasks assigned to all team members in this project.",
                "Confirm Project Delete",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Warning);

            if (confirm != DialogResult.Yes) return;

            triggerBtn.Enabled = false;
            try
            {
                await Task.Run(() =>
                {
                    using (SqlConnection conn = DbHelper.GetConnection())
                    {
                        conn.Open();
                        using (SqlTransaction trans = conn.BeginTransaction())
                        {
                            try
                            {
                                using (SqlCommand delTasksCmd = new SqlCommand("DELETE FROM Tasks WHERE ProjectID = @PID", conn, trans))
                                {
                                    delTasksCmd.Parameters.AddWithValue("@PID", projId);
                                    delTasksCmd.ExecuteNonQuery();
                                }

                                using (SqlCommand delMembersCmd = new SqlCommand("DELETE FROM ProjectMembers WHERE ProjectID = @PID", conn, trans))
                                {
                                    delMembersCmd.Parameters.AddWithValue("@PID", projId);
                                    delMembersCmd.ExecuteNonQuery();
                                }

                                using (SqlCommand delProjCmd = new SqlCommand("DELETE FROM Projects WHERE ProjectID = @PID", conn, trans))
                                {
                                    delProjCmd.Parameters.AddWithValue("@PID", projId);
                                    delProjCmd.ExecuteNonQuery();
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

                if (selectedProjectId == projId)
                    selectedProjectId = 0;

                await NetworkClientManager.SendEventAsync("PROJECT_ADDED", 0, "Project Deleted", $"Project \"{projName}\" was removed");

                MessageBox.Show($"Project \"{projName}\" and all its tasks have been deleted.", "Project Deleted", MessageBoxButtons.OK, MessageBoxIcon.Information);
                await LoadProjectsDataAsync(showProgressUi: false);
            }
            catch (SqlException ex)
            {
                triggerBtn.Enabled = true;
                MessageBox.Show("Error deleting project: " + ex.Message, "Database Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private async Task SelectProjectAsync(int projId)
        {
            selectedProjectId = projId;

            foreach (Control c in flpProjectsList.Controls)
            {
                if (c is Panel card && card.Tag is int id)
                {
                    card.BackColor = (id == projId) ? Color.FromArgb(248, 250, 252) : Color.White;
                }
            }

            await LoadProjectTeamAsync(projId);
        }

        private void ClearTeamPanel()
        {
            panel2.Controls.Clear();
            Label lblEmpty = new Label
            {
                Text = "Select a project to view its team",
                Font = new Font("Segoe UI", 12F, FontStyle.Bold),
                ForeColor = Color.FromArgb(100, 116, 139),
                Location = new Point(16, 20),
                AutoSize = true
            };
            panel2.Controls.Add(lblEmpty);
        }

        private async Task LoadProjectTeamAsync(int projId)
        {
            _teamCts?.Cancel();
            _teamCts?.Dispose();
            _teamCts = new CancellationTokenSource();
            CancellationToken token = _teamCts.Token;

            string projectName = "Project";
            List<ProjectMemberItem> members = null;

            try
            {
                var result = await Task.Run(() =>
                {
                    token.ThrowIfCancellationRequested();
                    string pName = "Project";
                    var list = new List<ProjectMemberItem>();

                    using (SqlConnection conn = DbHelper.GetConnection())
                    {
                        conn.Open();

                        string batchSql = @"
                            SELECT ProjectName FROM Projects WHERE ProjectID = @PID;

                            SELECT DISTINCT U.UserID, U.FullName, U.Email, ISNULL(U.IsOnline, 0) AS IsOnline
                            FROM Users U
                            WHERE U.UserID IN (
                                SELECT OwnerID FROM Projects WHERE ProjectID = @PID
                                UNION
                                SELECT UserID FROM ProjectMembers WHERE ProjectID = @PID
                            )
                            ORDER BY U.FullName ASC;";

                        using (SqlCommand cmd = new SqlCommand(batchSql, conn))
                        {
                            cmd.Parameters.AddWithValue("@PID", projId);
                            using (SqlDataReader r = cmd.ExecuteReader())
                            {
                                if (r.Read() && r["ProjectName"] != DBNull.Value)
                                    pName = r["ProjectName"].ToString();

                                if (r.NextResult())
                                {
                                    while (r.Read())
                                    {
                                        token.ThrowIfCancellationRequested();
                                        list.Add(new ProjectMemberItem
                                        {
                                            FullName = r["FullName"].ToString(),
                                            Email = r["Email"].ToString(),
                                            IsOnline = Convert.ToBoolean(r["IsOnline"])
                                        });
                                    }
                                }
                            }
                        }
                    }

                    return (pName, list);
                }, token);

                if (token.IsCancellationRequested || this.IsDisposed) return;

                projectName = result.pName;
                members = result.list;
            }
            catch (OperationCanceledException)
            {
                return;
            }
            catch (SqlException ex)
            {
                MessageBox.Show("Error loading team: " + ex.Message, "Database Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            if (members == null) return;

            panel2.SuspendLayout();
            panel2.Controls.Clear();

            Label lblHeader = new Label
            {
                Text = $"Team {projectName} Project",
                Font = new Font("Segoe UI", 18F, FontStyle.Bold),
                ForeColor = Color.FromArgb(27, 37, 64),
                Location = new Point(16, 16),
                AutoSize = true
            };

            Label lblSub = new Label
            {
                Text = "Members see the project as soon as you add them",
                Font = new Font("Segoe UI", 9.8F, FontStyle.Regular),
                ForeColor = Color.FromArgb(100, 116, 139),
                Location = new Point(18, 54),
                AutoSize = true
            };

            panel2.Controls.Add(lblHeader);
            panel2.Controls.Add(lblSub);

            int y = 96;
            foreach (var m in members)
            {
                Panel rowPanel = new Panel
                {
                    Location = new Point(16, y),
                    Size = new Size(panel2.ClientSize.Width - 36, 54),
                    Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
                };

                string initial = !string.IsNullOrWhiteSpace(m.FullName) ? m.FullName.Substring(0, 1).ToUpper() : "?";
                Label avatar = new Label
                {
                    Text = initial,
                    Size = new Size(44, 44),
                    Location = new Point(0, 5),
                    BackColor = Color.FromArgb(226, 232, 240),
                    ForeColor = Color.FromArgb(30, 41, 59),
                    Font = new Font("Segoe UI", 13F, FontStyle.Bold),
                    TextAlign = ContentAlignment.MiddleCenter
                };

                Label lblMName = new Label
                {
                    Text = m.FullName,
                    Font = new Font("Segoe UI Semibold", 10.5F, FontStyle.Bold),
                    ForeColor = Color.FromArgb(15, 23, 42),
                    Location = new Point(56, 5),
                    AutoSize = true
                };

                Label lblMEmail = new Label
                {
                    Text = m.Email,
                    Font = new Font("Segoe UI", 8.5F, FontStyle.Regular),
                    ForeColor = Color.FromArgb(100, 116, 139),
                    Location = new Point(56, 28),
                    AutoSize = true
                };

                Label lblStatus = new Label
                {
                    Text = m.IsOnline ? "● Online" : "● Offline",
                    Font = new Font("Segoe UI Semibold", 9.2F, FontStyle.Bold),
                    ForeColor = m.IsOnline ? Color.LimeGreen : Color.FromArgb(148, 163, 184),
                    AutoSize = true,
                    Top = 16,
                    Anchor = AnchorStyles.Top | AnchorStyles.Right
                };
                lblStatus.Left = rowPanel.Width - lblStatus.Width - 6;

                rowPanel.Controls.Add(avatar);
                rowPanel.Controls.Add(lblMName);
                rowPanel.Controls.Add(lblMEmail);
                rowPanel.Controls.Add(lblStatus);

                panel2.Controls.Add(rowPanel);
                y += 60;
            }

            panel2.ResumeLayout();
        }

        private async void btnNewProject_Click(object sender, EventArgs e)
        {
            New_Project newProjectForm = new New_Project();
            newProjectForm.ShowDialog();
            await LoadProjectsDataAsync(showProgressUi: false);
            await NetworkClientManager.SendEventAsync("PROJECT_ADDED", 0, "New Project Created", "A new team project has been added");
        }

        private async void btnEdit_Click(object sender, EventArgs e)
        {
            if (selectedProjectId == 0) return;
            TeamMember teamMemberForm = new TeamMember(selectedProjectId);
            teamMemberForm.ShowDialog();
            await LoadProjectsDataAsync(showProgressUi: false);
        }

        private void button1_Click(object sender, EventArgs e)
        {
            ReportProjectTeam reportProjectForm = new ReportProjectTeam();
            reportProjectForm.ShowDialog();
        }

        private void btnReportProject_Click(object sender, EventArgs e)
        {
            if (selectedProjectId == 0) return;
            ReportProjectTeam reportProjectForm = new ReportProjectTeam(selectedProjectId);
            reportProjectForm.ShowDialog();
        }

        private void Project_Load(object sender, EventArgs e)
        {
            if (!this.TopLevel)
            {
                plnProject.Dock = DockStyle.Fill;
            }
            FixResponsiveLayout(_isLoadingProjects && pbAsyncLoad.Visible);
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (_projectTcpHandler != null)
            {
                NetworkClientManager.MessageReceived -= _projectTcpHandler;
            }
            _loadCts?.Cancel();
            _loadCts?.Dispose();
            _teamCts?.Cancel();
            _teamCts?.Dispose();
            base.OnFormClosing(e);
        }

        private void label1_Click(object sender, EventArgs e) { }
        private void label1_Click_1(object sender, EventArgs e) { }
        private void pbCompletion_Click(object sender, EventArgs e) { }
        private void label10_Click(object sender, EventArgs e) { }
        private void label11_Click(object sender, EventArgs e) { }
        private void label15_Click(object sender, EventArgs e) { }
        private void label9_Click(object sender, EventArgs e) { }
        private void lblDote1_Click(object sender, EventArgs e) { }
        private void label24_Click(object sender, EventArgs e) { }
        private void label30_Click(object sender, EventArgs e) { }
        private void plnProject_Paint(object sender, PaintEventArgs e) { }
        private void btnNavDashboard_Click(object sender, EventArgs e) { }
        private void newProjectTaskToolStripMenuItem_Click(object sender, EventArgs e) { }
        private void contextMenuStrip1_Opening(object sender, CancelEventArgs e) { }
        private void newPersonalTaskToolStripMenuItem_Click(object sender, EventArgs e) { }
        private void panel2_Paint(object sender, PaintEventArgs e) { }
        private void textBoxSearch_TextChanged(object sender, EventArgs e) { }
        private void btnAdd_Click(object sender, EventArgs e) { }
        private void label31_Click(object sender, EventArgs e) { }
        private void label30_Click_1(object sender, EventArgs e) { }
        private void label28_Click(object sender, EventArgs e) { }
        private void label29_Click(object sender, EventArgs e) { }
        private void label26_Click(object sender, EventArgs e) { }
        private void label27_Click(object sender, EventArgs e) { }
        private void label24_Click_1(object sender, EventArgs e) { }
        private void label25_Click(object sender, EventArgs e) { }
        private void label12_Click(object sender, EventArgs e) { }
        private void label23_Click(object sender, EventArgs e) { }
        private void label21_Click(object sender, EventArgs e) { }
        private void label22_Click(object sender, EventArgs e) { }
        private void flowLayoutPanel5_Paint(object sender, PaintEventArgs e) { }
        private void flowLayoutPanel4_Paint(object sender, PaintEventArgs e) { }
        private void label19_Click(object sender, EventArgs e) { }
        private void label20_Click(object sender, EventArgs e) { }
        private void label17_Click(object sender, EventArgs e) { }
        private void label18_Click(object sender, EventArgs e) { }
        private void flowLayoutPanel3_Paint(object sender, PaintEventArgs e) { }
        private void label13_Click(object sender, EventArgs e) { }
        private void label14_Click(object sender, EventArgs e) { }
        private void flowLayoutPanel2_Paint(object sender, PaintEventArgs e) { }
        private void label15_Click_1(object sender, EventArgs e) { }
        private void flowLayoutPanel1_Paint(object sender, PaintEventArgs e) { }
        private void label16_Click(object sender, EventArgs e) { }
        private void label11_Click_1(object sender, EventArgs e) { }
        private void label10_Click_1(object sender, EventArgs e) { }
        private void label9_Click_1(object sender, EventArgs e) { }
        private void label8_Click(object sender, EventArgs e) { }
        private void lblDate_Click(object sender, EventArgs e) { }
        private void panel1_Paint(object sender, PaintEventArgs e) { }
        private void label3_Click(object sender, EventArgs e) { }
        private void label2_Click(object sender, EventArgs e) { }
        private void label1_Click_2(object sender, EventArgs e) { }
        private void progressBar1_Click(object sender, EventArgs e) { }
        private void label7_Click(object sender, EventArgs e) { }
        private void label6_Click(object sender, EventArgs e) { }
        private void label5_Click(object sender, EventArgs e) { }
        private void label4_Click(object sender, EventArgs e) { }
        private void lblTitleProjects_Click(object sender, EventArgs e) { }
        private void lblEmail_Click(object sender, EventArgs e) { }
        private void lblUserName_Click(object sender, EventArgs e) { }
        private void btnSignOut_Click(object sender, EventArgs e)
        {
            this.DialogResult = DialogResult.Yes;
            this.Close();
        }
        private void lblNumNotif_Click(object sender, EventArgs e) { }
        private void btnNotifications_Click(object sender, EventArgs e) { }
        private void btnReports_Click(object sender, EventArgs e) { }
        private void btnWorkFlowBoard_Click(object sender, EventArgs e) { }
        private void btnProjects_Click(object sender, EventArgs e) { }
        private void lblTaskify_Click(object sender, EventArgs e) { }
        private void pnlSBProject_Paint(object sender, PaintEventArgs e) { }
        private void btnProfile_Click(object sender, EventArgs e) { }
    }
}