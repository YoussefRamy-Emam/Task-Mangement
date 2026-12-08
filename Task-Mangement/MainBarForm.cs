//using Microsoft.Data.SqlClient;
//using System;
//using System.Drawing;
//using System.Threading;
//using System.Threading.Tasks;
//using System.Windows.Forms;

//namespace Task_Mangement
//{
//    public partial class MainBarForm : Form
//    {
//        private Form _activeChildForm;
//        private CancellationTokenSource _badgeCts;

//        public MainBarForm()
//        {
//            InitializeComponent();
//            this.WindowState = FormWindowState.Maximized;

//            // فصل حدث الضغط بالخطأ على خلفية الـ Panel لمنع إعادة تحميل Dashboard بدون قصد
//            //plnMainPanel.Click -= btnNavDashboard_Click;

//            AnchorSidebarBottomControls();
//            plnMainBar.Resize += (s, e) => AnchorSidebarBottomControls();

//            // تحميل الإشعارات في الخلفية وفتح Dashboard مرة واحدة فقط
//            _ = UpdateNotificationBadgeAsync();
//            btnNavDashboard_Click(btnNavDashboard, EventArgs.Empty);
//        }

//        // تثبيت الاسم والإيميل وزرار Sign out في أسفل الشريط الجانبي دائماً
//        private void AnchorSidebarBottomControls()
//        {
//            int bottomMargin = 22;
//            int h = plnMainBar.ClientSize.Height;
//            if (h <= 0) return;

//            btnSignOut.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;
//            lblEmail.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;
//            lblUserName.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;

//            btnSignOut.Top = h - btnSignOut.Height - bottomMargin;
//            lblEmail.Top = btnSignOut.Top - lblEmail.Height - 12;
//            lblUserName.Top = lblEmail.Top - lblUserName.Height - 6;
//        }

//        public async void UpdateNotificationBadge()
//        {
//            await UpdateNotificationBadgeAsync();
//        }

//        public async Task UpdateNotificationBadgeAsync()
//        {
//            _badgeCts?.Cancel();
//            _badgeCts?.Dispose();
//            _badgeCts = new CancellationTokenSource();
//            CancellationToken token = _badgeCts.Token;

//            try
//            {
//                int unreadCount = await Task.Run(() =>
//                {
//                    token.ThrowIfCancellationRequested();
//                    using (SqlConnection conn = DbHelper.GetConnection())
//                    {
//                        string query = "SELECT COUNT(*) FROM Notifications WHERE UserID = @UserID AND IsRead = 0";
//                        using (SqlCommand cmd = new SqlCommand(query, conn))
//                        {
//                            cmd.Parameters.AddWithValue("@UserID", DbHelper.CurrentUserID);
//                            conn.Open();
//                            object res = cmd.ExecuteScalar();
//                            return res != null && res != DBNull.Value ? Convert.ToInt32(res) : 0;
//                        }
//                    }
//                }, token);

//                if (token.IsCancellationRequested || this.IsDisposed) return;

//                if (unreadCount > 0)
//                {
//                    lblNumNotif.Text = unreadCount.ToString();
//                    lblNumNotif.Visible = true;
//                }
//                else
//                {
//                    lblNumNotif.Visible = false;
//                }
//            }
//            catch (OperationCanceledException) { }
//            catch (SqlException)
//            {
//                if (!this.IsDisposed)
//                    lblNumNotif.Visible = false;
//            }
//        }

//        private void MainBarForm_Load(object sender, EventArgs e)
//        {
//            btnNavDashboard_Click(btnNavDashboard, EventArgs.Empty);
//        }

//        private void SetActiveButton(Button activeBtn)
//        {
//            Button[] allButtons = { btnNavDashboard, btnProjects, btnWorkFlowBoard, btnReport, btnProfile, btnNotifications };

//            foreach (Button btn in allButtons)
//            {
//                if (btn == activeBtn)
//                {
//                    btn.BackColor = Color.FromArgb(47, 111, 237);
//                    btn.FlatAppearance.BorderColor = Color.FromArgb(47, 111, 237);
//                    btn.ForeColor = Color.White;
//                }
//                else
//                {
//                    btn.BackColor = Color.FromArgb(27, 37, 64);
//                    btn.FlatAppearance.BorderColor = Color.FromArgb(27, 37, 64);
//                    btn.ForeColor = SystemColors.ControlDark;
//                }
//                btn.FlatStyle = FlatStyle.Flat;
//            }
//        }

//        // تفريغ وتنظيف الشاشة السابقة لمنع تسريب الذاكرة وتحسين سرعة التنقل
//        private void LoadMainScreen(Form hostForm, Control screenControl)
//        {
//            plnMainPanel.SuspendLayout();
//            plnMainPanel.Controls.Clear();

//            if (_activeChildForm != null && !_activeChildForm.IsDisposed)
//            {
//                _activeChildForm.Dispose();
//            }
//            _activeChildForm = hostForm;

//            screenControl.Dock = DockStyle.Fill;
//            plnMainPanel.Controls.Add(screenControl);
//            screenControl.BringToFront();
//            plnMainPanel.ResumeLayout(true);
//        }

//        private void btnNavDashboard_Click(object sender, EventArgs e)
//        {
//            SetActiveButton(btnNavDashboard);

//            Dashboard dashBoardForm = new Dashboard();
//            Control mainDashboardPanel = dashBoardForm.Controls["plnMainDashboard"];

//            if (mainDashboardPanel != null)
//            {
//                LoadMainScreen(dashBoardForm, mainDashboardPanel);
//            }
//        }

//        private void btnProjects_Click(object sender, EventArgs e)
//        {
//            SetActiveButton(btnProjects);

//            Project projectsForm = new Project();
//            Control mainProjectPanel = projectsForm.Controls["plnProject"];

//            if (mainProjectPanel != null)
//            {
//                LoadMainScreen(projectsForm, mainProjectPanel);
//            }
//        }

//        private void btnWorkFlowBoard_Click(object sender, EventArgs e)
//        {
//            SetActiveButton(btnWorkFlowBoard);

//            WorkFlow workFlowForm = new WorkFlow();
//            Control mainWorkFlowPanel = workFlowForm.Controls["plnWorkFlow"];

//            if (mainWorkFlowPanel != null)
//            {
//                LoadMainScreen(workFlowForm, mainWorkFlowPanel);
//            }
//        }

//        private void btnProfile_Click(object sender, EventArgs e)
//        {
//            SetActiveButton(btnProfile);

//            ProfileForm profileForm = new ProfileForm();
//            Control mainProfilePanel = profileForm.Controls["plnProfile"];

//            if (mainProfilePanel != null)
//            {
//                LoadMainScreen(profileForm, mainProfilePanel);
//            }
//        }

//        private void btnNotifications_Click(object sender, EventArgs e)
//        {
//            SetActiveButton(btnNotifications);

//            Notifications notificationsForm = new Notifications();
//            Control[] mainNotifSearch = notificationsForm.Controls.Find("pnlMainNotif", true);

//            if (mainNotifSearch.Length > 0)
//            {
//                Control mainNotifPanel = mainNotifSearch[0];
//                LoadMainScreen(notificationsForm, mainNotifPanel);
//            }
//            else
//            {
//                MessageBox.Show("خطأ: لم يتم العثور على الـ Panel المطلوبة!");
//            }
//        }

//        private void btnSignOut_Click(object sender, EventArgs e)
//        {
//            _badgeCts?.Cancel();
//            if (_activeChildForm != null && !_activeChildForm.IsDisposed)
//            {
//                _activeChildForm.Dispose();
//            }

//            DbHelper.CurrentUserID = 0;
//            DbHelper.CurrentFullName = null;
//            DbHelper.CurrentUsername = null;
//            DbHelper.CurrentEmail = null;
//            this.Close();
//        }

//        private void btnReport_Click(object sender, EventArgs e)
//        {
//            SetActiveButton(btnReport);

//            ReportForm reportsForm = new ReportForm();
//            Control mainReportsPanel = reportsForm.Controls["plnReport"];

//            if (mainReportsPanel != null)
//            {
//                LoadMainScreen(reportsForm, mainReportsPanel);
//            }
//        }

//        private void lblUserName_Click(object sender, EventArgs e) { }
//        private void plnMainBar_Paint(object sender, PaintEventArgs e) { }

//        private void MainBarForm_Load_1(object sender, EventArgs e)
//        {
//            lblUserName.Text = DbHelper.CurrentUsername;
//            lblEmail.Text = DbHelper.CurrentEmail;
//            AnchorSidebarBottomControls();
//        }

//        public void RefreshUserInfo()
//        {
//            lblUserName.Text = DbHelper.CurrentFullName;
//            lblEmail.Text = DbHelper.CurrentEmail;
//        }

//        protected override void OnFormClosing(FormClosingEventArgs e)
//        {
//            _badgeCts?.Cancel();
//            _badgeCts?.Dispose();
//            if (_activeChildForm != null && !_activeChildForm.IsDisposed)
//            {
//                _activeChildForm.Dispose();
//            }
//            base.OnFormClosing(e);
//        }
//    }
//}

using Microsoft.Data.SqlClient;
using System;
using System.Drawing;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Task_Mangement
{
    public partial class MainBarForm : Form
    {
        private Form _activeChildForm;
        private CancellationTokenSource _badgeCts;

        public MainBarForm()
        {
            InitializeComponent();
            this.WindowState = FormWindowState.Maximized;

            // منع إعادة تحميل Dashboard عند الضغط بالخطأ على خلفية الـ Panel
            plnMainPanel.Click -= btnNavDashboard_Click;

            AnchorSidebarBottomControls();
            plnMainBar.Resize += (s, e) => AnchorSidebarBottomControls();

            // تحميل الإشعارات وفتح Dashboard مرة واحدة فقط عند التشغيل
            _ = UpdateNotificationBadgeAsync();
            btnNavDashboard_Click(btnNavDashboard, EventArgs.Empty);
        }

        // تثبيت الاسم والإيميل وزرار Sign out في أسفل الشريط الجانبي دائماً
        private void AnchorSidebarBottomControls()
        {
            int bottomMargin = 22;
            int h = plnMainBar.ClientSize.Height;
            if (h <= 0) return;

            btnSignOut.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;
            lblEmail.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;
            lblUserName.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;

            btnSignOut.Top = h - btnSignOut.Height - bottomMargin;
            lblEmail.Top = btnSignOut.Top - lblEmail.Height - 12;
            lblUserName.Top = lblEmail.Top - lblUserName.Height - 6;
        }

        public async void UpdateNotificationBadge()
        {
            await UpdateNotificationBadgeAsync();
        }

        public async Task UpdateNotificationBadgeAsync()
        {
            _badgeCts?.Cancel();
            _badgeCts?.Dispose();
            _badgeCts = new CancellationTokenSource();
            CancellationToken token = _badgeCts.Token;

            try
            {
                int unreadCount = await Task.Run(() =>
                {
                    token.ThrowIfCancellationRequested();
                    using (SqlConnection conn = DbHelper.GetConnection())
                    {
                        string query = "SELECT COUNT(*) FROM Notifications WHERE UserID = @UserID AND IsRead = 0";
                        using (SqlCommand cmd = new SqlCommand(query, conn))
                        {
                            cmd.Parameters.AddWithValue("@UserID", DbHelper.CurrentUserID);
                            conn.Open();
                            object res = cmd.ExecuteScalar();
                            return res != null && res != DBNull.Value ? Convert.ToInt32(res) : 0;
                        }
                    }
                }, token);

                if (token.IsCancellationRequested || this.IsDisposed) return;

                if (unreadCount > 0)
                {
                    lblNumNotif.Text = unreadCount.ToString();
                    lblNumNotif.Visible = true;
                }
                else
                {
                    lblNumNotif.Visible = false;
                }
            }
            catch (OperationCanceledException) { }
            catch (SqlException)
            {
                if (!this.IsDisposed)
                    lblNumNotif.Visible = false;
            }
        }

        private void MainBarForm_Load(object sender, EventArgs e)
        {
            // فارغة لمنع استدعاء Dashboard مرتين إذا كانت مربوطة في Designer
        }

        private void SetActiveButton(Button activeBtn)
        {
            Button[] allButtons = { btnNavDashboard, btnProjects, btnWorkFlowBoard, btnReport, btnProfile, btnNotifications };

            foreach (Button btn in allButtons)
            {
                if (btn == activeBtn)
                {
                    btn.BackColor = Color.FromArgb(47, 111, 237);
                    btn.FlatAppearance.BorderColor = Color.FromArgb(47, 111, 237);
                    btn.ForeColor = Color.White;
                }
                else
                {
                    btn.BackColor = Color.FromArgb(27, 37, 64);
                    btn.FlatAppearance.BorderColor = Color.FromArgb(27, 37, 64);
                    btn.ForeColor = SystemColors.ControlDark;
                }
                btn.FlatStyle = FlatStyle.Flat;
            }
        }

        // تفريغ وتنظيف الشاشة السابقة لمنع تسريب الذاكرة وتحسين سرعة التنقل
        private void LoadMainScreen(Form hostForm, Control screenControl)
        {
            plnMainPanel.SuspendLayout();
            plnMainPanel.Controls.Clear();

            if (_activeChildForm != null && !_activeChildForm.IsDisposed)
            {
                _activeChildForm.Dispose();
            }
            _activeChildForm = hostForm;

            screenControl.Dock = DockStyle.Fill;
            plnMainPanel.Controls.Add(screenControl);
            screenControl.BringToFront();
            plnMainPanel.ResumeLayout(true);
        }

        private void btnNavDashboard_Click(object sender, EventArgs e)
        {
            SetActiveButton(btnNavDashboard);

            Dashboard dashBoardForm = new Dashboard();
            Control mainDashboardPanel = dashBoardForm.Controls["plnMainDashboard"];

            if (mainDashboardPanel != null)
            {
                LoadMainScreen(dashBoardForm, mainDashboardPanel);
            }
        }

        private void btnProjects_Click(object sender, EventArgs e)
        {
            SetActiveButton(btnProjects);

            Project projectsForm = new Project();
            Control mainProjectPanel = projectsForm.Controls["plnProject"];

            if (mainProjectPanel != null)
            {
                LoadMainScreen(projectsForm, mainProjectPanel);
            }
        }

        private void btnWorkFlowBoard_Click(object sender, EventArgs e)
        {
            SetActiveButton(btnWorkFlowBoard);

            WorkFlow workFlowForm = new WorkFlow();
            Control mainWorkFlowPanel = workFlowForm.Controls["plnWorkFlow"];

            if (mainWorkFlowPanel != null)
            {
                LoadMainScreen(workFlowForm, mainWorkFlowPanel);
            }
        }

        private void btnProfile_Click(object sender, EventArgs e)
        {
            SetActiveButton(btnProfile);

            ProfileForm profileForm = new ProfileForm();
            Control mainProfilePanel = profileForm.Controls["plnProfile"];

            if (mainProfilePanel != null)
            {
                LoadMainScreen(profileForm, mainProfilePanel);
            }
        }

        private void btnNotifications_Click(object sender, EventArgs e)
        {
            SetActiveButton(btnNotifications);

            Notifications notificationsForm = new Notifications();
            Control[] mainNotifSearch = notificationsForm.Controls.Find("pnlMainNotif", true);

            if (mainNotifSearch.Length > 0)
            {
                Control mainNotifPanel = mainNotifSearch[0];
                LoadMainScreen(notificationsForm, mainNotifPanel);
            }
            else
            {
                MessageBox.Show("خطأ: لم يتم العثور على الـ Panel المطلوبة!");
            }
        }

        private void btnSignOut_Click(object sender, EventArgs e)
        {
            _badgeCts?.Cancel();
            if (_activeChildForm != null && !_activeChildForm.IsDisposed)
            {
                _activeChildForm.Dispose();
            }

            DbHelper.CurrentUserID = 0;
            DbHelper.CurrentFullName = null;
            DbHelper.CurrentUsername = null;
            DbHelper.CurrentEmail = null;
            this.Close();
        }

        private void btnReport_Click(object sender, EventArgs e)
        {
            SetActiveButton(btnReport);

            ReportForm reportsForm = new ReportForm();
            Control mainReportsPanel = reportsForm.Controls["plnReport"];

            if (mainReportsPanel != null)
            {
                LoadMainScreen(reportsForm, mainReportsPanel);
            }
        }

        private void lblUserName_Click(object sender, EventArgs e) { }
        private void plnMainBar_Paint(object sender, PaintEventArgs e) { }

        private void MainBarForm_Load_1(object sender, EventArgs e)
        {
            lblUserName.Text = DbHelper.CurrentUsername;
            lblEmail.Text = DbHelper.CurrentEmail;
            AnchorSidebarBottomControls();
        }

        public void RefreshUserInfo()
        {
            lblUserName.Text = DbHelper.CurrentFullName;
            lblEmail.Text = DbHelper.CurrentEmail;
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            _badgeCts?.Cancel();
            _badgeCts?.Dispose();
            if (_activeChildForm != null && !_activeChildForm.IsDisposed)
            {
                _activeChildForm.Dispose();
            }
            base.OnFormClosing(e);
        }
    }
}