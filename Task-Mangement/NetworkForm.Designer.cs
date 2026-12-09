using System.Drawing;
using System.Windows.Forms;

namespace Task_Mangement
{
    partial class NetworkForm
    {
        private System.ComponentModel.IContainer components = null;

        public Panel pnlNetworkMain;
        private Label lblHeader;
        private Label lblSubHeader;
        private Label lblConnStatus;
        private Panel pnlConnectionCard;
        private Label lblIp;
        private TextBox txtServerIp;
        private Label lblPort;
        private TextBox txtServerPort;
        private Button btnConnect;
        private Button btnDisconnect;
        private GroupBox grpMessage;
        private Label lblMsgType;
        private ComboBox cmbMsgType;
        private Label lblMsgText;
        private TextBox txtMessage;
        private Button btnSendMsg;
        private GroupBox grpNetworkLog;
        private ListBox lstClientLog;
        private Button btnClearClientLog;

        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        private void InitializeComponent()
        {
            this.pnlNetworkMain = new Panel();
            this.lblHeader = new Label();
            this.lblSubHeader = new Label();
            this.lblConnStatus = new Label();
            this.pnlConnectionCard = new Panel();
            this.lblIp = new Label();
            this.txtServerIp = new TextBox();
            this.lblPort = new Label();
            this.txtServerPort = new TextBox();
            this.btnConnect = new Button();
            this.btnDisconnect = new Button();
            this.grpMessage = new GroupBox();
            this.lblMsgType = new Label();
            this.cmbMsgType = new ComboBox();
            this.lblMsgText = new Label();
            this.txtMessage = new TextBox();
            this.btnSendMsg = new Button();
            this.grpNetworkLog = new GroupBox();
            this.lstClientLog = new ListBox();
            this.btnClearClientLog = new Button();

            this.pnlNetworkMain.SuspendLayout();
            this.pnlConnectionCard.SuspendLayout();
            this.grpMessage.SuspendLayout();
            this.grpNetworkLog.SuspendLayout();
            this.SuspendLayout();

            // pnlNetworkMain
            this.pnlNetworkMain.BackColor = Color.FromArgb(248, 250, 252);
            this.pnlNetworkMain.Dock = DockStyle.Fill;
            this.pnlNetworkMain.Padding = new Padding(24);
            this.pnlNetworkMain.Controls.Add(this.grpNetworkLog);
            this.pnlNetworkMain.Controls.Add(this.grpMessage);
            this.pnlNetworkMain.Controls.Add(this.pnlConnectionCard);
            this.pnlNetworkMain.Controls.Add(this.lblConnStatus);
            this.pnlNetworkMain.Controls.Add(this.lblSubHeader);
            this.pnlNetworkMain.Controls.Add(this.lblHeader);

            // lblHeader
            this.lblHeader.AutoSize = true;
            this.lblHeader.Font = new Font("Segoe UI", 18F, FontStyle.Bold);
            this.lblHeader.ForeColor = Color.FromArgb(15, 23, 42);
            this.lblHeader.Location = new Point(24, 18);
            this.lblHeader.Text = "Live Team Sync & TCP Network";

            // lblSubHeader
            this.lblSubHeader.AutoSize = true;
            this.lblSubHeader.Font = new Font("Segoe UI", 9.8F);
            this.lblSubHeader.ForeColor = Color.FromArgb(100, 116, 139);
            this.lblSubHeader.Location = new Point(26, 54);
            this.lblSubHeader.Text = "Connect to Taskify TCP Server for real-time task notifications and team broadcasts";

            // lblConnStatus
            this.lblConnStatus.AutoSize = false;
            this.lblConnStatus.Size = new Size(240, 34);
            this.lblConnStatus.Location = new Point(730, 24);
            this.lblConnStatus.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            this.lblConnStatus.BackColor = Color.FromArgb(220, 38, 38);
            this.lblConnStatus.ForeColor = Color.White;
            this.lblConnStatus.Font = new Font("Segoe UI", 9.5F, FontStyle.Bold);
            this.lblConnStatus.TextAlign = ContentAlignment.MiddleCenter;
            this.lblConnStatus.Text = "● Disconnected";

            // pnlConnectionCard
            this.pnlConnectionCard.BackColor = Color.White;
            this.pnlConnectionCard.BorderStyle = BorderStyle.FixedSingle;
            this.pnlConnectionCard.Location = new Point(24, 92);
            this.pnlConnectionCard.Size = new Size(946, 72);
            this.pnlConnectionCard.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            this.pnlConnectionCard.Controls.Add(this.lblIp);
            this.pnlConnectionCard.Controls.Add(this.txtServerIp);
            this.pnlConnectionCard.Controls.Add(this.lblPort);
            this.pnlConnectionCard.Controls.Add(this.txtServerPort);
            this.pnlConnectionCard.Controls.Add(this.btnConnect);
            this.pnlConnectionCard.Controls.Add(this.btnDisconnect);

            // lblIp
            this.lblIp.AutoSize = true;
            this.lblIp.Font = new Font("Segoe UI", 9.8F, FontStyle.Bold);
            this.lblIp.ForeColor = Color.FromArgb(30, 41, 59);
            this.lblIp.Location = new Point(18, 25);
            this.lblIp.Text = "Server IP:";

            // txtServerIp
            this.txtServerIp.Font = new Font("Segoe UI", 10.5F);
            this.txtServerIp.Location = new Point(98, 22);
            this.txtServerIp.Size = new Size(170, 27);
            this.txtServerIp.Text = "127.0.0.1";

            // lblPort
            this.lblPort.AutoSize = true;
            this.lblPort.Font = new Font("Segoe UI", 9.8F, FontStyle.Bold);
            this.lblPort.ForeColor = Color.FromArgb(30, 41, 59);
            this.lblPort.Location = new Point(290, 25);
            this.lblPort.Text = "Port:";

            // txtServerPort
            this.txtServerPort.Font = new Font("Segoe UI", 10.5F);
            this.txtServerPort.Location = new Point(338, 22);
            this.txtServerPort.Size = new Size(95, 27);
            this.txtServerPort.Text = "5000";

            // btnConnect
            this.btnConnect.BackColor = Color.FromArgb(22, 163, 74);
            this.btnConnect.FlatStyle = FlatStyle.Flat;
            this.btnConnect.FlatAppearance.BorderSize = 0;
            this.btnConnect.Font = new Font("Segoe UI", 9.5F, FontStyle.Bold);
            this.btnConnect.ForeColor = Color.White;
            this.btnConnect.Location = new Point(460, 18);
            this.btnConnect.Size = new Size(135, 35);
            this.btnConnect.Cursor = Cursors.Hand;
            this.btnConnect.Text = "Connect";
            this.btnConnect.Click += new System.EventHandler(this.btnConnect_Click);

            // btnDisconnect
            this.btnDisconnect.BackColor = Color.FromArgb(220, 38, 38);
            this.btnDisconnect.FlatStyle = FlatStyle.Flat;
            this.btnDisconnect.FlatAppearance.BorderSize = 0;
            this.btnDisconnect.Font = new Font("Segoe UI", 9.5F, FontStyle.Bold);
            this.btnDisconnect.ForeColor = Color.White;
            this.btnDisconnect.Location = new Point(608, 18);
            this.btnDisconnect.Size = new Size(135, 35);
            this.btnDisconnect.Cursor = Cursors.Hand;
            this.btnDisconnect.Enabled = false;
            this.btnDisconnect.Text = "Disconnect";
            this.btnDisconnect.Click += new System.EventHandler(this.btnDisconnect_Click);

            // grpMessage
            this.grpMessage.BackColor = Color.White;
            this.grpMessage.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
            this.grpMessage.ForeColor = Color.FromArgb(30, 41, 59);
            this.grpMessage.Location = new Point(24, 178);
            this.grpMessage.Size = new Size(946, 86);
            this.grpMessage.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            this.grpMessage.Text = "Send Live Team Update / Message";
            this.grpMessage.Controls.Add(this.lblMsgType);
            this.grpMessage.Controls.Add(this.cmbMsgType);
            this.grpMessage.Controls.Add(this.lblMsgText);
            this.grpMessage.Controls.Add(this.txtMessage);
            this.grpMessage.Controls.Add(this.btnSendMsg);

            // lblMsgType
            this.lblMsgType.AutoSize = true;
            this.lblMsgType.Font = new Font("Segoe UI", 9.5F, FontStyle.Regular);
            this.lblMsgType.Location = new Point(18, 38);
            this.lblMsgType.Text = "Type:";

            // cmbMsgType
            this.cmbMsgType.DropDownStyle = ComboBoxStyle.DropDownList;
            this.cmbMsgType.Font = new Font("Segoe UI", 9.8F);
            this.cmbMsgType.Location = new Point(65, 34);
            this.cmbMsgType.Size = new Size(165, 27);
            this.cmbMsgType.Items.AddRange(new object[] { "TEAM_MSG", "STATUS_UPDATE", "URGENT_ALERT" });
            this.cmbMsgType.SelectedIndex = 0;

            // lblMsgText
            this.lblMsgText.AutoSize = true;
            this.lblMsgText.Font = new Font("Segoe UI", 9.5F, FontStyle.Regular);
            this.lblMsgText.Location = new Point(248, 38);
            this.lblMsgText.Text = "Message:";

            // txtMessage
            this.txtMessage.Font = new Font("Segoe UI", 10F);
            this.txtMessage.Location = new Point(318, 34);
            this.txtMessage.Size = new Size(465, 27);
            this.txtMessage.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;

            // btnSendMsg
            this.btnSendMsg.BackColor = Color.FromArgb(47, 111, 237);
            this.btnSendMsg.FlatStyle = FlatStyle.Flat;
            this.btnSendMsg.FlatAppearance.BorderSize = 0;
            this.btnSendMsg.Font = new Font("Segoe UI", 9.5F, FontStyle.Bold);
            this.btnSendMsg.ForeColor = Color.White;
            this.btnSendMsg.Location = new Point(796, 30);
            this.btnSendMsg.Size = new Size(132, 34);
            this.btnSendMsg.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            this.btnSendMsg.Cursor = Cursors.Hand;
            this.btnSendMsg.Enabled = false;
            this.btnSendMsg.Text = "Send Now";
            this.btnSendMsg.Click += new System.EventHandler(this.btnSendMsg_Click);

            // grpNetworkLog
            this.grpNetworkLog.BackColor = Color.White;
            this.grpNetworkLog.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
            this.grpNetworkLog.ForeColor = Color.FromArgb(30, 41, 59);
            this.grpNetworkLog.Location = new Point(24, 278);
            this.grpNetworkLog.Size = new Size(946, 310);
            this.grpNetworkLog.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
            this.grpNetworkLog.Text = "TCP Client Activity & Received Stream Log";
            this.grpNetworkLog.Controls.Add(this.lstClientLog);
            this.grpNetworkLog.Controls.Add(this.btnClearClientLog);

            // btnClearClientLog
            this.btnClearClientLog.BackColor = Color.FromArgb(241, 245, 249);
            this.btnClearClientLog.FlatStyle = FlatStyle.Flat;
            this.btnClearClientLog.Font = new Font("Segoe UI", 8.5F, FontStyle.Bold);
            this.btnClearClientLog.ForeColor = Color.FromArgb(71, 85, 105);
            this.btnClearClientLog.Location = new Point(842, 4);
            this.btnClearClientLog.Size = new Size(92, 24);
            this.btnClearClientLog.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            this.btnClearClientLog.Cursor = Cursors.Hand;
            this.btnClearClientLog.Text = "Clear Log";
            this.btnClearClientLog.Click += new System.EventHandler(this.btnClearClientLog_Click);

            // lstClientLog
            this.lstClientLog.Location = new Point(12, 32);
            this.lstClientLog.Size = new Size(922, 266);
            this.lstClientLog.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
            this.lstClientLog.Font = new Font("Consolas", 9.3F, FontStyle.Regular);
            this.lstClientLog.BorderStyle = BorderStyle.FixedSingle;
            this.lstClientLog.HorizontalScrollbar = true;

            // NetworkForm
            this.AutoScaleDimensions = new SizeF(7F, 15F);
            this.AutoScaleMode = AutoScaleMode.Font;
            this.ClientSize = new Size(994, 612);
            this.Controls.Add(this.pnlNetworkMain);
            this.Name = "NetworkForm";
            this.Text = "Network Sync";

            this.pnlNetworkMain.ResumeLayout(false);
            this.pnlNetworkMain.PerformLayout();
            this.pnlConnectionCard.ResumeLayout(false);
            this.pnlConnectionCard.PerformLayout();
            this.grpMessage.ResumeLayout(false);
            this.grpMessage.PerformLayout();
            this.grpNetworkLog.ResumeLayout(false);
            this.ResumeLayout(false);
        }
    }
}