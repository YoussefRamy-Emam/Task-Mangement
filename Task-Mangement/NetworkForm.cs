using Microsoft.Data.SqlClient;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Task_Mangement
{
    public partial class NetworkForm : Form
    {
        private Label _lblProject;
        private ComboBox _cmbProject;

        private class ProjectOption
        {
            public int ID { get; set; }
            public string Name { get; set; }
            public override string ToString() => Name;
        }

        public NetworkForm()
        {
            InitializeComponent();
            SetupProjectSelectorUi();
            InitializeNetworkView();
            _ = LoadUserProjectsAsync();
        }

        private void SetupProjectSelectorUi()
        {
            Control parentContainer = cmbMsgType.Parent;
            if (parentContainer == null) return;

            int startX = 16;
            foreach (Control c in parentContainer.Controls)
            {
                if (c is Label lbl && lbl.Text.Trim().StartsWith("Type", StringComparison.OrdinalIgnoreCase))
                {
                    startX = lbl.Left;
                    break;
                }
            }

            _lblProject = new Label
            {
                AutoSize = true,
                Text = "Project:",
                Font = new Font("Segoe UI", 9.5F, FontStyle.Regular),
                ForeColor = Color.FromArgb(30, 41, 59),
                Location = new Point(startX, cmbMsgType.Top + 4)
            };

            _cmbProject = new ComboBox
            {
                Name = "cmbTargetProject",
                DropDownStyle = ComboBoxStyle.DropDownList,
                Font = cmbMsgType.Font,
                Size = new Size(195, cmbMsgType.Height),
                Location = new Point(_lblProject.Left + 58, cmbMsgType.Top)
            };
            _cmbProject.Items.Add(new ProjectOption { ID = 0, Name = "All Teams (Broadcast)" });
            _cmbProject.SelectedIndex = 0;

            parentContainer.Controls.Add(_lblProject);
            parentContainer.Controls.Add(_cmbProject);

            // إزاحة Type و Message لليمين
            int shiftX = 265;
            foreach (Control c in parentContainer.Controls)
            {
                if (c == _lblProject || c == _cmbProject || c == btnSendMsg) continue;
                c.Left += shiftX;
            }

            txtMessage.Anchor = AnchorStyles.Top | AnchorStyles.Left;
            btnSendMsg.Anchor = AnchorStyles.Top | AnchorStyles.Left;
            btnSendMsg.Visible = true;
            btnSendMsg.BringToFront();

            Action layoutMessageRow = () =>
            {
                if (pnlNetworkMain == null || pnlNetworkMain.IsDisposed) return;

                // العرض الفعلي للمساحة الظاهرة داخل MainBarForm
                int visibleContainerWidth = pnlNetworkMain.ClientSize.Width - (grpMessage.Left * 2);
                if (visibleContainerWidth <= 400) return;

                grpMessage.Width = visibleContainerWidth;

                int btnWidth = 135;
                int rightMargin = 16;
                int gap = 10;

                int btnLeft = grpMessage.ClientSize.Width - btnWidth - rightMargin;
                if (btnLeft < txtMessage.Left + 120)
                    btnLeft = txtMessage.Left + 120;

                txtMessage.Width = btnLeft - txtMessage.Left - gap;
                btnSendMsg.Location = new Point(btnLeft, txtMessage.Top - 3);
                btnSendMsg.Size = new Size(btnWidth, 34);
            };

            // إعادة ضبط المقاسات فور إلحاق اللوحة في MainBarForm وعند تغيير حجم النافذة
            pnlNetworkMain.ParentChanged += (s, e) => layoutMessageRow();
            pnlNetworkMain.Resize += (s, e) => layoutMessageRow();
            layoutMessageRow();
        }

        private async Task LoadUserProjectsAsync()
        {
            try
            {
                var projects = await Task.Run(() =>
                {
                    var list = new List<ProjectOption>();
                    using (SqlConnection conn = DbHelper.GetConnection())
                    {
                        conn.Open();
                        string query = @"SELECT DISTINCT P.ProjectID, P.ProjectName
                                         FROM Projects P
                                         LEFT JOIN ProjectMembers PM ON P.ProjectID = PM.ProjectID
                                         WHERE P.OwnerID = @UserID OR PM.UserID = @UserID
                                         ORDER BY P.ProjectName ASC";

                        using (SqlCommand cmd = new SqlCommand(query, conn))
                        {
                            cmd.Parameters.AddWithValue("@UserID", DbHelper.CurrentUserID);
                            using (SqlDataReader r = cmd.ExecuteReader())
                            {
                                while (r.Read())
                                {
                                    list.Add(new ProjectOption
                                    {
                                        ID = Convert.ToInt32(r["ProjectID"]),
                                        Name = r["ProjectName"].ToString()
                                    });
                                }
                            }
                        }
                    }
                    return list;
                });

                if (pnlNetworkMain == null || pnlNetworkMain.IsDisposed) return;

                _cmbProject.Items.Clear();
                _cmbProject.Items.Add(new ProjectOption { ID = 0, Name = "All Teams (Broadcast)" });
                foreach (var p in projects)
                {
                    _cmbProject.Items.Add(p);
                }
                _cmbProject.SelectedIndex = 0;
            }
            catch (SqlException) { }
        }

        private void InitializeNetworkView()
        {
            txtServerIp.Text = NetworkClientManager.ServerIp;
            txtServerPort.Text = NetworkClientManager.ServerPort.ToString();

            if (cmbMsgType.Items.Count > 0 && cmbMsgType.SelectedIndex < 0)
                cmbMsgType.SelectedIndex = 0;

            lstClientLog.Items.Clear();
            foreach (string entry in NetworkClientManager.GetLogsSnapshot())
            {
                lstClientLog.Items.Add(entry);
            }
            if (lstClientLog.Items.Count > 0)
                lstClientLog.TopIndex = lstClientLog.Items.Count - 1;

            ApplyConnectionStateToUi(
                NetworkClientManager.IsConnected,
                NetworkClientManager.IsConnected
                    ? $"Connected ({NetworkClientManager.ServerIp}:{NetworkClientManager.ServerPort})"
                    : "Disconnected"
            );

            NetworkClientManager.ConnectionStatusChanged += OnNetworkStatusChanged;
            NetworkClientManager.LogAdded += OnNetworkLogAdded;

            pnlNetworkMain.Disposed += (s, e) =>
            {
                NetworkClientManager.ConnectionStatusChanged -= OnNetworkStatusChanged;
                NetworkClientManager.LogAdded -= OnNetworkLogAdded;
            };

            txtMessage.KeyDown += (s, e) =>
            {
                if (e.KeyCode == Keys.Enter && btnSendMsg.Enabled)
                {
                    e.SuppressKeyPress = true;
                    btnSendMsg_Click(btnSendMsg, EventArgs.Empty);
                }
            };
        }

        private void OnNetworkStatusChanged(bool connected, string statusText)
        {
            if (pnlNetworkMain == null || pnlNetworkMain.IsDisposed || !pnlNetworkMain.IsHandleCreated) return;

            if (pnlNetworkMain.InvokeRequired)
            {
                pnlNetworkMain.BeginInvoke(new Action(() => ApplyConnectionStateToUi(connected, statusText)));
                return;
            }
            ApplyConnectionStateToUi(connected, statusText);
        }

        private void ApplyConnectionStateToUi(bool connected, string statusText)
        {
            txtServerIp.Enabled = !connected;
            txtServerPort.Enabled = !connected;
            btnConnect.Enabled = !connected;
            btnDisconnect.Enabled = connected;
            btnSendMsg.Enabled = connected;
            if (_cmbProject != null) _cmbProject.Enabled = connected;

            lblConnStatus.Text = $"● {statusText}";
            lblConnStatus.BackColor = connected
                ? Color.FromArgb(22, 163, 74)
                : Color.FromArgb(220, 38, 38);
        }

        private void OnNetworkLogAdded(string formattedEntry)
        {
            if (pnlNetworkMain == null || pnlNetworkMain.IsDisposed || !pnlNetworkMain.IsHandleCreated) return;

            if (pnlNetworkMain.InvokeRequired)
            {
                pnlNetworkMain.BeginInvoke(new Action(() => AppendLogEntry(formattedEntry)));
                return;
            }
            AppendLogEntry(formattedEntry);
        }

        private void AppendLogEntry(string formattedEntry)
        {
            lstClientLog.Items.Add(formattedEntry);
            lstClientLog.TopIndex = lstClientLog.Items.Count - 1;
        }

        private async void btnConnect_Click(object sender, EventArgs e)
        {
            string ip = txtServerIp.Text.Trim();
            if (string.IsNullOrWhiteSpace(ip))
            {
                MessageBox.Show("Please enter the Server IP address (e.g., 127.0.0.1).", "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                txtServerIp.Focus();
                return;
            }

            if (!int.TryParse(txtServerPort.Text.Trim(), out int port) || port < 1024 || port > 65535)
            {
                MessageBox.Show("Please enter a valid Port number (1024 - 65535).", "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                txtServerPort.Focus();
                return;
            }

            btnConnect.Enabled = false;
            btnConnect.Text = "Connecting...";

            try
            {
                var result = await NetworkClientManager.ConnectAsync(ip, port);
                if (!result.Success)
                {
                    MessageBox.Show(result.Message, "Connection Failed", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
            finally
            {
                if (!pnlNetworkMain.IsDisposed)
                {
                    btnConnect.Text = "Connect";
                    if (!NetworkClientManager.IsConnected)
                        btnConnect.Enabled = true;
                }
            }
        }

        private void btnDisconnect_Click(object sender, EventArgs e)
        {
            NetworkClientManager.Disconnect("Disconnected by user from Network Sync panel.");
        }

        private async void btnSendMsg_Click(object sender, EventArgs e)
        {
            if (!NetworkClientManager.IsConnected)
            {
                MessageBox.Show("You must connect to the TCP Server before sending messages.", "Not Connected", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            string msg = txtMessage.Text.Trim();
            if (string.IsNullOrWhiteSpace(msg))
            {
                MessageBox.Show("Please enter a message to send.", "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                txtMessage.Focus();
                return;
            }

            ProjectOption selectedProj = _cmbProject?.SelectedItem as ProjectOption ?? new ProjectOption { ID = 0, Name = "All Teams (Broadcast)" };
            string type = cmbMsgType.SelectedItem?.ToString() ?? "TEAM_MSG";
            string senderName = string.IsNullOrWhiteSpace(DbHelper.CurrentFullName) ? "Team Member" : DbHelper.CurrentFullName;

            btnSendMsg.Enabled = false;
            try
            {
                bool sent = false;

                if (selectedProj.ID == 0)
                {
                    // بث عام لجميع المتصلين بالسيرفر
                    string broadcastTitle = $"{senderName} [{type}]";
                    sent = await NetworkClientManager.SendEventAsync(type, 0, broadcastTitle, msg);
                }
                else
                {
                    // إرسال مخصص لأعضاء المشروع المحدد فقط (قاعدة البيانات + TCP)
                    string projTitle = $"[{selectedProj.Name}] {senderName} ({type})";
                    List<int> memberIds = await Task.Run(() =>
                    {
                        var ids = new List<int>();
                        using (SqlConnection conn = DbHelper.GetConnection())
                        {
                            conn.Open();

                            string notifyQuery = @"INSERT INTO Notifications (UserID, Title, Details, Category, IsRead, CreatedAt)
                                                   SELECT DISTINCT MemberID, @Title, @Details, 'Project', 0, GETDATE()
                                                   FROM (
                                                       SELECT OwnerID AS MemberID FROM Projects WHERE ProjectID = @ProjectID
                                                       UNION
                                                       SELECT UserID AS MemberID FROM ProjectMembers WHERE ProjectID = @ProjectID
                                                   ) AllMembers
                                                   WHERE MemberID <> @CurrentUserID";

                            using (SqlCommand notifCmd = new SqlCommand(notifyQuery, conn))
                            {
                                notifCmd.Parameters.AddWithValue("@Title", projTitle);
                                notifCmd.Parameters.AddWithValue("@Details", msg);
                                notifCmd.Parameters.AddWithValue("@ProjectID", selectedProj.ID);
                                notifCmd.Parameters.AddWithValue("@CurrentUserID", DbHelper.CurrentUserID);
                                notifCmd.ExecuteNonQuery();
                            }

                            string membersQuery = @"SELECT DISTINCT MemberID FROM (
                                                        SELECT OwnerID AS MemberID FROM Projects WHERE ProjectID = @ProjectID
                                                        UNION
                                                        SELECT UserID AS MemberID FROM ProjectMembers WHERE ProjectID = @ProjectID
                                                    ) M WHERE MemberID <> @CurrentUserID";

                            using (SqlCommand memCmd = new SqlCommand(membersQuery, conn))
                            {
                                memCmd.Parameters.AddWithValue("@ProjectID", selectedProj.ID);
                                memCmd.Parameters.AddWithValue("@CurrentUserID", DbHelper.CurrentUserID);
                                using (SqlDataReader r = memCmd.ExecuteReader())
                                {
                                    while (r.Read())
                                        ids.Add(Convert.ToInt32(r["MemberID"]));
                                }
                            }
                        }
                        return ids;
                    });

                    if (memberIds.Count == 0)
                    {
                        MessageBox.Show("No other team members are assigned to this project yet.", "Info", MessageBoxButtons.OK, MessageBoxIcon.Information);
                        return;
                    }

                    foreach (int memberId in memberIds)
                    {
                        bool ok = await NetworkClientManager.SendEventAsync(type, memberId, projTitle, msg);
                        if (ok) sent = true;
                    }
                }

                if (sent)
                {
                    txtMessage.Clear();
                    txtMessage.Focus();
                }
                else
                {
                    MessageBox.Show("Failed to send message over TCP connection.", "Send Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
            catch (SqlException ex)
            {
                MessageBox.Show("Database error while routing project message: " + ex.Message, "Database Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                if (!pnlNetworkMain.IsDisposed && NetworkClientManager.IsConnected)
                    btnSendMsg.Enabled = true;
            }
        }

        private void btnClearClientLog_Click(object sender, EventArgs e)
        {
            lstClientLog.Items.Clear();
        }

        private void NetworkForm_Load(object sender, EventArgs e)
        {

        }
    }
}