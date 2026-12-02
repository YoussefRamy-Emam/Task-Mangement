using Microsoft.Data.SqlClient;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Task_Mangement
{
    public partial class MainBarForm : Form
    {
        public MainBarForm()
        {
            InitializeComponent();
            this.WindowState = FormWindowState.Maximized;

            AnchorSidebarBottomControls();
            plnMainBar.Resize += (s, e) => AnchorSidebarBottomControls();

            UpdateNotificationBadge();
            MainBarForm_Load(null, null);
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

        public void UpdateNotificationBadge()
        {
            try
            {
                using (SqlConnection conn = DbHelper.GetConnection())
                {
                    string query = "SELECT COUNT(*) FROM Notifications WHERE UserID = @UserID AND IsRead = 0";
                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@UserID", DbHelper.CurrentUserID);
                        conn.Open();
                        int unreadCount = Convert.ToInt32(cmd.ExecuteScalar());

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
                }
            }
            catch (SqlException)
            {
                lblNumNotif.Visible = false;
            }
        }

        // 1. حدث فتح الفورم لأول مرة (بيخلي زر الداشبورد يفتح تلقائياً أول ما تدخل)
        private void MainBarForm_Load(object sender, EventArgs e)
        {
            btnNavDashboard_Click(btnNavDashboard, EventArgs.Empty);
        }

        // 2. دالة تلوين الأزرار (تفعيل الزر المضغوط وإلغاء الباقي)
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

        // 3. دالة تفريغ وعرض الـ Control أو الـ Panel داخل الشاشة الرئيسية
        private void LoadMainScreen(Control screenControl)
        {
            plnMainPanel.Controls.Clear();
            screenControl.Dock = DockStyle.Fill;
            plnMainPanel.Controls.Add(screenControl);
            screenControl.BringToFront();
        }

        // 4. زر الـ Dashboard
        private void btnNavDashboard_Click(object sender, EventArgs e)
        {
            SetActiveButton(btnNavDashboard);

            Dashboard DashBoardForm = new Dashboard();
            Control mainDashboardPanel = DashBoardForm.Controls["plnMainDashboard"];

            if (mainDashboardPanel != null)
            {
                LoadMainScreen(mainDashboardPanel);
            }
        }

        // 5. زر الـ Projects
        private void btnProjects_Click(object sender, EventArgs e)
        {
            SetActiveButton(btnProjects);

            Project projectsForm = new Project();
            Control mainProjectPanel = projectsForm.Controls["plnProject"];

            if (mainProjectPanel != null)
            {
                LoadMainScreen(mainProjectPanel);
            }
        }

        // 6. زر الـ WorkFlow Board
        private void btnWorkFlowBoard_Click(object sender, EventArgs e)
        {
            SetActiveButton(btnWorkFlowBoard);

            WorkFlow workFlowForm = new WorkFlow();
            Control mainWorkFlowPanel = workFlowForm.Controls["plnWorkFlow"];

            if (mainWorkFlowPanel != null)
            {
                LoadMainScreen(mainWorkFlowPanel);
            }
        }

        // 7. زر الـ Profile
        private void btnProfile_Click(object sender, EventArgs e)
        {
            SetActiveButton(btnProfile);

            ProfileForm profileForm = new ProfileForm();
            Control mainProfilePanel = profileForm.Controls["plnProfile"];

            if (mainProfilePanel != null)
            {
                LoadMainScreen(mainProfilePanel);
            }
        }

        // 8. زر الـ Notifications
        private void btnNotifications_Click(object sender, EventArgs e)
        {
            SetActiveButton(btnNotifications);

            Notifications notificationsForm = new Notifications();
            Control[] mainNotifSearch = notificationsForm.Controls.Find("pnlMainNotif", true);

            if (mainNotifSearch.Length > 0)
            {
                Control mainNotifPanel = mainNotifSearch[0];
                LoadMainScreen(mainNotifPanel);
            }
            else
            {
                MessageBox.Show("خطأ: لم يتم العثور على الـ Panel المطلوبة!");
            }
        }

        // 9. زر تسجيل الخروج (Sign Out)
        private void btnSignOut_Click(object sender, EventArgs e)
        {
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
                LoadMainScreen(mainReportsPanel);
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
    }
}