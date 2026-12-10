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
            this.pnlNetworkMain = new System.Windows.Forms.Panel();
            this.grpNetworkLog = new System.Windows.Forms.GroupBox();
            this.lstClientLog = new System.Windows.Forms.ListBox();
            this.btnClearClientLog = new System.Windows.Forms.Button();
            this.grpMessage = new System.Windows.Forms.GroupBox();
            this.lblMsgType = new System.Windows.Forms.Label();
            this.cmbMsgType = new System.Windows.Forms.ComboBox();
            this.lblMsgText = new System.Windows.Forms.Label();
            this.txtMessage = new System.Windows.Forms.TextBox();
            this.btnSendMsg = new System.Windows.Forms.Button();
            this.pnlConnectionCard = new System.Windows.Forms.Panel();
            this.lblIp = new System.Windows.Forms.Label();
            this.txtServerIp = new System.Windows.Forms.TextBox();
            this.lblPort = new System.Windows.Forms.Label();
            this.txtServerPort = new System.Windows.Forms.TextBox();
            this.btnConnect = new System.Windows.Forms.Button();
            this.btnDisconnect = new System.Windows.Forms.Button();
            this.lblConnStatus = new System.Windows.Forms.Label();
            this.lblSubHeader = new System.Windows.Forms.Label();
            this.lblHeader = new System.Windows.Forms.Label();
            this.pnlNetworkMain.SuspendLayout();
            this.grpNetworkLog.SuspendLayout();
            this.grpMessage.SuspendLayout();
            this.pnlConnectionCard.SuspendLayout();
            this.SuspendLayout();
            // 
            // pnlNetworkMain
            // 
            this.pnlNetworkMain.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(248)))), ((int)(((byte)(250)))), ((int)(((byte)(252)))));
            this.pnlNetworkMain.Controls.Add(this.grpNetworkLog);
            this.pnlNetworkMain.Controls.Add(this.grpMessage);
            this.pnlNetworkMain.Controls.Add(this.pnlConnectionCard);
            this.pnlNetworkMain.Controls.Add(this.lblConnStatus);
            this.pnlNetworkMain.Controls.Add(this.lblSubHeader);
            this.pnlNetworkMain.Controls.Add(this.lblHeader);
            this.pnlNetworkMain.Dock = System.Windows.Forms.DockStyle.Fill;
            this.pnlNetworkMain.Location = new System.Drawing.Point(0, 0);
            this.pnlNetworkMain.Name = "pnlNetworkMain";
            this.pnlNetworkMain.Padding = new System.Windows.Forms.Padding(27, 26, 27, 26);
            this.pnlNetworkMain.Size = new System.Drawing.Size(1136, 653);
            this.pnlNetworkMain.TabIndex = 0;
            // 
            // grpNetworkLog
            // 
            this.grpNetworkLog.Anchor = ((System.Windows.Forms.AnchorStyles)((((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom) 
            | System.Windows.Forms.AnchorStyles.Left) 
            | System.Windows.Forms.AnchorStyles.Right)));
            this.grpNetworkLog.BackColor = System.Drawing.Color.White;
            this.grpNetworkLog.Controls.Add(this.lstClientLog);
            this.grpNetworkLog.Controls.Add(this.btnClearClientLog);
            this.grpNetworkLog.Font = new System.Drawing.Font("Segoe UI", 10F, System.Drawing.FontStyle.Bold);
            this.grpNetworkLog.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(30)))), ((int)(((byte)(41)))), ((int)(((byte)(59)))));
            this.grpNetworkLog.Location = new System.Drawing.Point(27, 297);
            this.grpNetworkLog.Name = "grpNetworkLog";
            this.grpNetworkLog.Size = new System.Drawing.Size(1988, 877);
            this.grpNetworkLog.TabIndex = 0;
            this.grpNetworkLog.TabStop = false;
            this.grpNetworkLog.Text = "TCP Client Activity & Received Stream Log";
            // 
            // lstClientLog
            // 
            this.lstClientLog.Anchor = ((System.Windows.Forms.AnchorStyles)((((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom) 
            | System.Windows.Forms.AnchorStyles.Left) 
            | System.Windows.Forms.AnchorStyles.Right)));
            this.lstClientLog.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle;
            this.lstClientLog.Font = new System.Drawing.Font("Consolas", 9.3F);
            this.lstClientLog.HorizontalScrollbar = true;
            this.lstClientLog.ItemHeight = 18;
            this.lstClientLog.Location = new System.Drawing.Point(25, 39);
            this.lstClientLog.Name = "lstClientLog";
            this.lstClientLog.Size = new System.Drawing.Size(1031, 272);
            this.lstClientLog.TabIndex = 0;
            // 
            // btnClearClientLog
            // 
            this.btnClearClientLog.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right)));
            this.btnClearClientLog.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(241)))), ((int)(((byte)(245)))), ((int)(((byte)(249)))));
            this.btnClearClientLog.Cursor = System.Windows.Forms.Cursors.Hand;
            this.btnClearClientLog.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnClearClientLog.Font = new System.Drawing.Font("Segoe UI", 8.5F, System.Drawing.FontStyle.Bold);
            this.btnClearClientLog.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(71)))), ((int)(((byte)(85)))), ((int)(((byte)(105)))));
            this.btnClearClientLog.Location = new System.Drawing.Point(1869, 4);
            this.btnClearClientLog.Name = "btnClearClientLog";
            this.btnClearClientLog.Size = new System.Drawing.Size(105, 26);
            this.btnClearClientLog.TabIndex = 1;
            this.btnClearClientLog.Text = "Clear Log";
            this.btnClearClientLog.UseVisualStyleBackColor = false;
            this.btnClearClientLog.Click += new System.EventHandler(this.btnClearClientLog_Click);
            // 
            // grpMessage
            // 
            this.grpMessage.Anchor = ((System.Windows.Forms.AnchorStyles)(((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left) 
            | System.Windows.Forms.AnchorStyles.Right)));
            this.grpMessage.BackColor = System.Drawing.Color.White;
            this.grpMessage.Controls.Add(this.lblMsgType);
            this.grpMessage.Controls.Add(this.cmbMsgType);
            this.grpMessage.Controls.Add(this.lblMsgText);
            this.grpMessage.Controls.Add(this.txtMessage);
            this.grpMessage.Controls.Add(this.btnSendMsg);
            this.grpMessage.Font = new System.Drawing.Font("Segoe UI", 10F, System.Drawing.FontStyle.Bold);
            this.grpMessage.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(30)))), ((int)(((byte)(41)))), ((int)(((byte)(59)))));
            this.grpMessage.Location = new System.Drawing.Point(27, 190);
            this.grpMessage.Name = "grpMessage";
            this.grpMessage.Size = new System.Drawing.Size(1988, 92);
            this.grpMessage.TabIndex = 1;
            this.grpMessage.TabStop = false;
            this.grpMessage.Text = "Send Live Team Update / Message";
            // 
            // lblMsgType
            // 
            this.lblMsgType.AutoSize = true;
            this.lblMsgType.Font = new System.Drawing.Font("Segoe UI", 9.5F);
            this.lblMsgType.Location = new System.Drawing.Point(21, 41);
            this.lblMsgType.Name = "lblMsgType";
            this.lblMsgType.Size = new System.Drawing.Size(45, 21);
            this.lblMsgType.TabIndex = 0;
            this.lblMsgType.Text = "Type:";
            // 
            // cmbMsgType
            // 
            this.cmbMsgType.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.cmbMsgType.Font = new System.Drawing.Font("Segoe UI", 9.8F);
            this.cmbMsgType.Items.AddRange(new object[] {
            "TEAM_MSG",
            "STATUS_UPDATE",
            "URGENT_ALERT"});
            this.cmbMsgType.Location = new System.Drawing.Point(74, 36);
            this.cmbMsgType.Name = "cmbMsgType";
            this.cmbMsgType.Size = new System.Drawing.Size(188, 29);
            this.cmbMsgType.TabIndex = 1;
            // 
            // lblMsgText
            // 
            this.lblMsgText.AutoSize = true;
            this.lblMsgText.Font = new System.Drawing.Font("Segoe UI", 9.5F);
            this.lblMsgText.Location = new System.Drawing.Point(283, 41);
            this.lblMsgText.Name = "lblMsgText";
            this.lblMsgText.Size = new System.Drawing.Size(74, 21);
            this.lblMsgText.TabIndex = 2;
            this.lblMsgText.Text = "Message:";
            // 
            // txtMessage
            // 
            this.txtMessage.Anchor = ((System.Windows.Forms.AnchorStyles)(((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left) 
            | System.Windows.Forms.AnchorStyles.Right)));
            this.txtMessage.Font = new System.Drawing.Font("Segoe UI", 10F);
            this.txtMessage.Location = new System.Drawing.Point(363, 36);
            this.txtMessage.Name = "txtMessage";
            this.txtMessage.Size = new System.Drawing.Size(734, 30);
            this.txtMessage.TabIndex = 3;
            // 
            // btnSendMsg
            // 
            this.btnSendMsg.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right)));
            this.btnSendMsg.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(47)))), ((int)(((byte)(111)))), ((int)(((byte)(237)))));
            this.btnSendMsg.Cursor = System.Windows.Forms.Cursors.Hand;
            this.btnSendMsg.Enabled = false;
            this.btnSendMsg.FlatAppearance.BorderSize = 0;
            this.btnSendMsg.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnSendMsg.Font = new System.Drawing.Font("Segoe UI", 9.5F, System.Drawing.FontStyle.Bold);
            this.btnSendMsg.ForeColor = System.Drawing.Color.White;
            this.btnSendMsg.Location = new System.Drawing.Point(1817, 32);
            this.btnSendMsg.Name = "btnSendMsg";
            this.btnSendMsg.Size = new System.Drawing.Size(151, 36);
            this.btnSendMsg.TabIndex = 4;
            this.btnSendMsg.Text = "Send Now";
            this.btnSendMsg.UseVisualStyleBackColor = false;
            this.btnSendMsg.Click += new System.EventHandler(this.btnSendMsg_Click);
            // 
            // pnlConnectionCard
            // 
            this.pnlConnectionCard.Anchor = ((System.Windows.Forms.AnchorStyles)(((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left) 
            | System.Windows.Forms.AnchorStyles.Right)));
            this.pnlConnectionCard.BackColor = System.Drawing.Color.White;
            this.pnlConnectionCard.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle;
            this.pnlConnectionCard.Controls.Add(this.lblIp);
            this.pnlConnectionCard.Controls.Add(this.txtServerIp);
            this.pnlConnectionCard.Controls.Add(this.lblPort);
            this.pnlConnectionCard.Controls.Add(this.txtServerPort);
            this.pnlConnectionCard.Controls.Add(this.btnConnect);
            this.pnlConnectionCard.Controls.Add(this.btnDisconnect);
            this.pnlConnectionCard.Location = new System.Drawing.Point(27, 98);
            this.pnlConnectionCard.Name = "pnlConnectionCard";
            this.pnlConnectionCard.Size = new System.Drawing.Size(1988, 77);
            this.pnlConnectionCard.TabIndex = 2;
            // 
            // lblIp
            // 
            this.lblIp.AutoSize = true;
            this.lblIp.Font = new System.Drawing.Font("Segoe UI", 9.8F, System.Drawing.FontStyle.Bold);
            this.lblIp.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(30)))), ((int)(((byte)(41)))), ((int)(((byte)(59)))));
            this.lblIp.Location = new System.Drawing.Point(21, 27);
            this.lblIp.Name = "lblIp";
            this.lblIp.Size = new System.Drawing.Size(87, 23);
            this.lblIp.TabIndex = 0;
            this.lblIp.Text = "Server IP:";
            // 
            // txtServerIp
            // 
            this.txtServerIp.Font = new System.Drawing.Font("Segoe UI", 10.5F);
            this.txtServerIp.Location = new System.Drawing.Point(112, 23);
            this.txtServerIp.Name = "txtServerIp";
            this.txtServerIp.Size = new System.Drawing.Size(194, 31);
            this.txtServerIp.TabIndex = 1;
            this.txtServerIp.Text = "127.0.0.1";
            // 
            // lblPort
            // 
            this.lblPort.AutoSize = true;
            this.lblPort.Font = new System.Drawing.Font("Segoe UI", 9.8F, System.Drawing.FontStyle.Bold);
            this.lblPort.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(30)))), ((int)(((byte)(41)))), ((int)(((byte)(59)))));
            this.lblPort.Location = new System.Drawing.Point(331, 27);
            this.lblPort.Name = "lblPort";
            this.lblPort.Size = new System.Drawing.Size(48, 23);
            this.lblPort.TabIndex = 2;
            this.lblPort.Text = "Port:";
            // 
            // txtServerPort
            // 
            this.txtServerPort.Font = new System.Drawing.Font("Segoe UI", 10.5F);
            this.txtServerPort.Location = new System.Drawing.Point(386, 23);
            this.txtServerPort.Name = "txtServerPort";
            this.txtServerPort.Size = new System.Drawing.Size(108, 31);
            this.txtServerPort.TabIndex = 3;
            this.txtServerPort.Text = "5000";
            // 
            // btnConnect
            // 
            this.btnConnect.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(22)))), ((int)(((byte)(163)))), ((int)(((byte)(74)))));
            this.btnConnect.Cursor = System.Windows.Forms.Cursors.Hand;
            this.btnConnect.FlatAppearance.BorderSize = 0;
            this.btnConnect.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnConnect.Font = new System.Drawing.Font("Segoe UI", 9.5F, System.Drawing.FontStyle.Bold);
            this.btnConnect.ForeColor = System.Drawing.Color.White;
            this.btnConnect.Location = new System.Drawing.Point(526, 19);
            this.btnConnect.Name = "btnConnect";
            this.btnConnect.Size = new System.Drawing.Size(154, 37);
            this.btnConnect.TabIndex = 4;
            this.btnConnect.Text = "Connect";
            this.btnConnect.UseVisualStyleBackColor = false;
            this.btnConnect.Click += new System.EventHandler(this.btnConnect_Click);
            // 
            // btnDisconnect
            // 
            this.btnDisconnect.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(220)))), ((int)(((byte)(38)))), ((int)(((byte)(38)))));
            this.btnDisconnect.Cursor = System.Windows.Forms.Cursors.Hand;
            this.btnDisconnect.Enabled = false;
            this.btnDisconnect.FlatAppearance.BorderSize = 0;
            this.btnDisconnect.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnDisconnect.Font = new System.Drawing.Font("Segoe UI", 9.5F, System.Drawing.FontStyle.Bold);
            this.btnDisconnect.ForeColor = System.Drawing.Color.White;
            this.btnDisconnect.Location = new System.Drawing.Point(695, 19);
            this.btnDisconnect.Name = "btnDisconnect";
            this.btnDisconnect.Size = new System.Drawing.Size(154, 37);
            this.btnDisconnect.TabIndex = 5;
            this.btnDisconnect.Text = "Disconnect";
            this.btnDisconnect.UseVisualStyleBackColor = false;
            this.btnDisconnect.Click += new System.EventHandler(this.btnDisconnect_Click);
            // 
            // lblConnStatus
            // 
            this.lblConnStatus.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right)));
            this.lblConnStatus.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(220)))), ((int)(((byte)(38)))), ((int)(((byte)(38)))));
            this.lblConnStatus.Font = new System.Drawing.Font("Segoe UI", 9.5F, System.Drawing.FontStyle.Bold);
            this.lblConnStatus.ForeColor = System.Drawing.Color.White;
            this.lblConnStatus.Location = new System.Drawing.Point(1741, 26);
            this.lblConnStatus.Name = "lblConnStatus";
            this.lblConnStatus.Size = new System.Drawing.Size(274, 36);
            this.lblConnStatus.TabIndex = 3;
            this.lblConnStatus.Text = "● Disconnected";
            this.lblConnStatus.TextAlign = System.Drawing.ContentAlignment.MiddleCenter;
            // 
            // lblSubHeader
            // 
            this.lblSubHeader.AutoSize = true;
            this.lblSubHeader.Font = new System.Drawing.Font("Segoe UI", 9.8F);
            this.lblSubHeader.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(100)))), ((int)(((byte)(116)))), ((int)(((byte)(139)))));
            this.lblSubHeader.Location = new System.Drawing.Point(30, 58);
            this.lblSubHeader.Name = "lblSubHeader";
            this.lblSubHeader.Size = new System.Drawing.Size(632, 23);
            this.lblSubHeader.TabIndex = 4;
            this.lblSubHeader.Text = "Connect to Taskify TCP Server for real-time task notifications and team broadcast" +
    "s";
            // 
            // lblHeader
            // 
            this.lblHeader.AutoSize = true;
            this.lblHeader.Font = new System.Drawing.Font("Segoe UI", 18F, System.Drawing.FontStyle.Bold);
            this.lblHeader.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(15)))), ((int)(((byte)(23)))), ((int)(((byte)(42)))));
            this.lblHeader.Location = new System.Drawing.Point(27, 19);
            this.lblHeader.Name = "lblHeader";
            this.lblHeader.Size = new System.Drawing.Size(429, 41);
            this.lblHeader.TabIndex = 5;
            this.lblHeader.Text = "Live Team Sync & TCP Network";
            // 
            // NetworkForm
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(8F, 16F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.ClientSize = new System.Drawing.Size(1136, 653);
            this.Controls.Add(this.pnlNetworkMain);
            this.Name = "NetworkForm";
            this.Text = "Network Sync";
            this.Load += new System.EventHandler(this.NetworkForm_Load);
            this.pnlNetworkMain.ResumeLayout(false);
            this.pnlNetworkMain.PerformLayout();
            this.grpNetworkLog.ResumeLayout(false);
            this.grpMessage.ResumeLayout(false);
            this.grpMessage.PerformLayout();
            this.pnlConnectionCard.ResumeLayout(false);
            this.pnlConnectionCard.PerformLayout();
            this.ResumeLayout(false);

        }
    }
}