using System.Drawing;
using System.Windows.Forms;

namespace TaskifyServer
{
    partial class ServerForm
    {
        private System.ComponentModel.IContainer components = null;

        private Panel pnlHeader;
        private Label lblTitle;
        private Label lblSubtitle;
        private Label lblServerStatus;
        private Panel pnlControls;
        private Label lblPort;
        private TextBox txtPort;
        private Button btnStartServer;
        private Button btnStopServer;
        private GroupBox grpClients;
        private ListBox lstConnectedClients;
        private GroupBox grpLogs;
        private ListBox lstServerLogs;
        private Button btnClearLogs;
        private Panel pnlBroadcast;
        private Label lblBroadcast;
        private TextBox txtBroadcastMessage;
        private Button btnSendBroadcast;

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
            this.pnlHeader = new System.Windows.Forms.Panel();
            this.lblTitle = new System.Windows.Forms.Label();
            this.lblSubtitle = new System.Windows.Forms.Label();
            this.lblServerStatus = new System.Windows.Forms.Label();
            this.pnlControls = new System.Windows.Forms.Panel();
            this.lblPort = new System.Windows.Forms.Label();
            this.txtPort = new System.Windows.Forms.TextBox();
            this.btnStartServer = new System.Windows.Forms.Button();
            this.btnStopServer = new System.Windows.Forms.Button();
            this.grpClients = new System.Windows.Forms.GroupBox();
            this.lstConnectedClients = new System.Windows.Forms.ListBox();
            this.grpLogs = new System.Windows.Forms.GroupBox();
            this.lstServerLogs = new System.Windows.Forms.ListBox();
            this.btnClearLogs = new System.Windows.Forms.Button();
            this.pnlBroadcast = new System.Windows.Forms.Panel();
            this.lblBroadcast = new System.Windows.Forms.Label();
            this.txtBroadcastMessage = new System.Windows.Forms.TextBox();
            this.btnSendBroadcast = new System.Windows.Forms.Button();
            this.pnlHeader.SuspendLayout();
            this.pnlControls.SuspendLayout();
            this.grpClients.SuspendLayout();
            this.grpLogs.SuspendLayout();
            this.pnlBroadcast.SuspendLayout();
            this.SuspendLayout();
            // 
            // pnlHeader
            // 
            this.pnlHeader.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(27)))), ((int)(((byte)(37)))), ((int)(((byte)(64)))));
            this.pnlHeader.Controls.Add(this.lblTitle);
            this.pnlHeader.Controls.Add(this.lblSubtitle);
            this.pnlHeader.Controls.Add(this.lblServerStatus);
            this.pnlHeader.Dock = System.Windows.Forms.DockStyle.Top;
            this.pnlHeader.Location = new System.Drawing.Point(0, 0);
            this.pnlHeader.Name = "pnlHeader";
            this.pnlHeader.Size = new System.Drawing.Size(1097, 81);
            this.pnlHeader.TabIndex = 3;
            // 
            // lblTitle
            // 
            this.lblTitle.AutoSize = true;
            this.lblTitle.Font = new System.Drawing.Font("Segoe UI", 15F, System.Drawing.FontStyle.Bold);
            this.lblTitle.ForeColor = System.Drawing.Color.White;
            this.lblTitle.Location = new System.Drawing.Point(23, 15);
            this.lblTitle.Name = "lblTitle";
            this.lblTitle.Size = new System.Drawing.Size(358, 35);
            this.lblTitle.TabIndex = 0;
            this.lblTitle.Text = "Taskify Real-Time TCP Server";
            // 
            // lblSubtitle
            // 
            this.lblSubtitle.AutoSize = true;
            this.lblSubtitle.Font = new System.Drawing.Font("Segoe UI", 9.5F);
            this.lblSubtitle.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(203)))), ((int)(((byte)(213)))), ((int)(((byte)(225)))));
            this.lblSubtitle.Location = new System.Drawing.Point(25, 47);
            this.lblSubtitle.Name = "lblSubtitle";
            this.lblSubtitle.Size = new System.Drawing.Size(440, 21);
            this.lblSubtitle.TabIndex = 1;
            this.lblSubtitle.Text = "Multi-Client Notification & Task Synchronization Hub (127.0.0.1)";
            // 
            // lblServerStatus
            // 
            this.lblServerStatus.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right)));
            this.lblServerStatus.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(220)))), ((int)(((byte)(38)))), ((int)(((byte)(38)))));
            this.lblServerStatus.Font = new System.Drawing.Font("Segoe UI", 9.5F, System.Drawing.FontStyle.Bold);
            this.lblServerStatus.ForeColor = System.Drawing.Color.White;
            this.lblServerStatus.Location = new System.Drawing.Point(1657, 22);
            this.lblServerStatus.Name = "lblServerStatus";
            this.lblServerStatus.Size = new System.Drawing.Size(286, 36);
            this.lblServerStatus.TabIndex = 2;
            this.lblServerStatus.Text = "● Status: Stopped";
            this.lblServerStatus.TextAlign = System.Drawing.ContentAlignment.MiddleCenter;
            // 
            // pnlControls
            // 
            this.pnlControls.BackColor = System.Drawing.Color.White;
            this.pnlControls.Controls.Add(this.lblPort);
            this.pnlControls.Controls.Add(this.txtPort);
            this.pnlControls.Controls.Add(this.btnStartServer);
            this.pnlControls.Controls.Add(this.btnStopServer);
            this.pnlControls.Dock = System.Windows.Forms.DockStyle.Top;
            this.pnlControls.Location = new System.Drawing.Point(0, 81);
            this.pnlControls.Name = "pnlControls";
            this.pnlControls.Size = new System.Drawing.Size(1097, 66);
            this.pnlControls.TabIndex = 2;
            // 
            // lblPort
            // 
            this.lblPort.AutoSize = true;
            this.lblPort.Font = new System.Drawing.Font("Segoe UI", 10F, System.Drawing.FontStyle.Bold);
            this.lblPort.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(30)))), ((int)(((byte)(41)))), ((int)(((byte)(59)))));
            this.lblPort.Location = new System.Drawing.Point(25, 21);
            this.lblPort.Name = "lblPort";
            this.lblPort.Size = new System.Drawing.Size(83, 23);
            this.lblPort.TabIndex = 0;
            this.lblPort.Text = "TCP Port:";
            // 
            // txtPort
            // 
            this.txtPort.Font = new System.Drawing.Font("Segoe UI", 10.5F);
            this.txtPort.Location = new System.Drawing.Point(114, 18);
            this.txtPort.Name = "txtPort";
            this.txtPort.Size = new System.Drawing.Size(125, 31);
            this.txtPort.TabIndex = 1;
            this.txtPort.Text = "5000";
            // 
            // btnStartServer
            // 
            this.btnStartServer.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(22)))), ((int)(((byte)(163)))), ((int)(((byte)(74)))));
            this.btnStartServer.Cursor = System.Windows.Forms.Cursors.Hand;
            this.btnStartServer.FlatAppearance.BorderSize = 0;
            this.btnStartServer.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnStartServer.Font = new System.Drawing.Font("Segoe UI", 9.5F, System.Drawing.FontStyle.Bold);
            this.btnStartServer.ForeColor = System.Drawing.Color.White;
            this.btnStartServer.Location = new System.Drawing.Point(261, 15);
            this.btnStartServer.Name = "btnStartServer";
            this.btnStartServer.Size = new System.Drawing.Size(154, 36);
            this.btnStartServer.TabIndex = 2;
            this.btnStartServer.Text = "Start Server";
            this.btnStartServer.UseVisualStyleBackColor = false;
            this.btnStartServer.Click += new System.EventHandler(this.btnStartServer_Click);
            // 
            // btnStopServer
            // 
            this.btnStopServer.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(220)))), ((int)(((byte)(38)))), ((int)(((byte)(38)))));
            this.btnStopServer.Cursor = System.Windows.Forms.Cursors.Hand;
            this.btnStopServer.Enabled = false;
            this.btnStopServer.FlatAppearance.BorderSize = 0;
            this.btnStopServer.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnStopServer.Font = new System.Drawing.Font("Segoe UI", 9.5F, System.Drawing.FontStyle.Bold);
            this.btnStopServer.ForeColor = System.Drawing.Color.White;
            this.btnStopServer.Location = new System.Drawing.Point(429, 15);
            this.btnStopServer.Name = "btnStopServer";
            this.btnStopServer.Size = new System.Drawing.Size(154, 36);
            this.btnStopServer.TabIndex = 3;
            this.btnStopServer.Text = "Stop Server";
            this.btnStopServer.UseVisualStyleBackColor = false;
            this.btnStopServer.Click += new System.EventHandler(this.btnStopServer_Click);
            // 
            // grpClients
            // 
            this.grpClients.Anchor = ((System.Windows.Forms.AnchorStyles)(((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom) 
            | System.Windows.Forms.AnchorStyles.Left)));
            this.grpClients.Controls.Add(this.lstConnectedClients);
            this.grpClients.Font = new System.Drawing.Font("Segoe UI", 10F, System.Drawing.FontStyle.Bold);
            this.grpClients.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(30)))), ((int)(((byte)(41)))), ((int)(((byte)(59)))));
            this.grpClients.Location = new System.Drawing.Point(23, 162);
            this.grpClients.Name = "grpClients";
            this.grpClients.Size = new System.Drawing.Size(354, 379);
            this.grpClients.TabIndex = 1;
            this.grpClients.TabStop = false;
            this.grpClients.Text = "Connected Clients (0)";
            // 
            // lstConnectedClients
            // 
            this.lstConnectedClients.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle;
            this.lstConnectedClients.Dock = System.Windows.Forms.DockStyle.Fill;
            this.lstConnectedClients.Font = new System.Drawing.Font("Segoe UI", 9.5F);
            this.lstConnectedClients.ItemHeight = 21;
            this.lstConnectedClients.Location = new System.Drawing.Point(3, 26);
            this.lstConnectedClients.Name = "lstConnectedClients";
            this.lstConnectedClients.Size = new System.Drawing.Size(348, 350);
            this.lstConnectedClients.TabIndex = 0;
            // 
            // grpLogs
            // 
            this.grpLogs.Anchor = ((System.Windows.Forms.AnchorStyles)((((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom) 
            | System.Windows.Forms.AnchorStyles.Left) 
            | System.Windows.Forms.AnchorStyles.Right)));
            this.grpLogs.Controls.Add(this.lstServerLogs);
            this.grpLogs.Controls.Add(this.btnClearLogs);
            this.grpLogs.Font = new System.Drawing.Font("Segoe UI", 10F, System.Drawing.FontStyle.Bold);
            this.grpLogs.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(30)))), ((int)(((byte)(41)))), ((int)(((byte)(59)))));
            this.grpLogs.Location = new System.Drawing.Point(395, 162);
            this.grpLogs.Name = "grpLogs";
            this.grpLogs.Size = new System.Drawing.Size(679, 379);
            this.grpLogs.TabIndex = 0;
            this.grpLogs.TabStop = false;
            this.grpLogs.Text = "Server Network Activity Log";
            // 
            // lstServerLogs
            // 
            this.lstServerLogs.Anchor = ((System.Windows.Forms.AnchorStyles)((((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom) 
            | System.Windows.Forms.AnchorStyles.Left) 
            | System.Windows.Forms.AnchorStyles.Right)));
            this.lstServerLogs.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle;
            this.lstServerLogs.Font = new System.Drawing.Font("Consolas", 9.2F);
            this.lstServerLogs.HorizontalScrollbar = true;
            this.lstServerLogs.ItemHeight = 18;
            this.lstServerLogs.Location = new System.Drawing.Point(7, 30);
            this.lstServerLogs.Name = "lstServerLogs";
            this.lstServerLogs.Size = new System.Drawing.Size(665, 326);
            this.lstServerLogs.TabIndex = 0;
            // 
            // btnClearLogs
            // 
            this.btnClearLogs.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right)));
            this.btnClearLogs.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(241)))), ((int)(((byte)(245)))), ((int)(((byte)(249)))));
            this.btnClearLogs.Cursor = System.Windows.Forms.Cursors.Hand;
            this.btnClearLogs.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnClearLogs.Font = new System.Drawing.Font("Segoe UI", 8.5F, System.Drawing.FontStyle.Bold);
            this.btnClearLogs.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(71)))), ((int)(((byte)(85)))), ((int)(((byte)(105)))));
            this.btnClearLogs.Location = new System.Drawing.Point(569, 2);
            this.btnClearLogs.Name = "btnClearLogs";
            this.btnClearLogs.Size = new System.Drawing.Size(101, 26);
            this.btnClearLogs.TabIndex = 1;
            this.btnClearLogs.Text = "Clear Log";
            this.btnClearLogs.UseVisualStyleBackColor = false;
            this.btnClearLogs.Click += new System.EventHandler(this.btnClearLogs_Click);
            // 
            // pnlBroadcast
            // 
            this.pnlBroadcast.BackColor = System.Drawing.Color.White;
            this.pnlBroadcast.Controls.Add(this.lblBroadcast);
            this.pnlBroadcast.Controls.Add(this.txtBroadcastMessage);
            this.pnlBroadcast.Controls.Add(this.btnSendBroadcast);
            this.pnlBroadcast.Dock = System.Windows.Forms.DockStyle.Bottom;
            this.pnlBroadcast.Location = new System.Drawing.Point(0, 556);
            this.pnlBroadcast.Name = "pnlBroadcast";
            this.pnlBroadcast.Size = new System.Drawing.Size(1097, 68);
            this.pnlBroadcast.TabIndex = 4;
            // 
            // lblBroadcast
            // 
            this.lblBroadcast.AutoSize = true;
            this.lblBroadcast.Font = new System.Drawing.Font("Segoe UI", 9.8F, System.Drawing.FontStyle.Bold);
            this.lblBroadcast.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(30)))), ((int)(((byte)(41)))), ((int)(((byte)(59)))));
            this.lblBroadcast.Location = new System.Drawing.Point(23, 22);
            this.lblBroadcast.Name = "lblBroadcast";
            this.lblBroadcast.Size = new System.Drawing.Size(139, 23);
            this.lblBroadcast.TabIndex = 0;
            this.lblBroadcast.Text = "Broadcast Alert:";
            // 
            // txtBroadcastMessage
            // 
            this.txtBroadcastMessage.Anchor = ((System.Windows.Forms.AnchorStyles)(((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left) 
            | System.Windows.Forms.AnchorStyles.Right)));
            this.txtBroadcastMessage.Font = new System.Drawing.Font("Segoe UI", 10F);
            this.txtBroadcastMessage.Location = new System.Drawing.Point(166, 19);
            this.txtBroadcastMessage.Name = "txtBroadcastMessage";
            this.txtBroadcastMessage.Size = new System.Drawing.Size(919, 30);
            this.txtBroadcastMessage.TabIndex = 1;
            // 
            // btnSendBroadcast
            // 
            this.btnSendBroadcast.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right)));
            this.btnSendBroadcast.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(47)))), ((int)(((byte)(111)))), ((int)(((byte)(237)))));
            this.btnSendBroadcast.Cursor = System.Windows.Forms.Cursors.Hand;
            this.btnSendBroadcast.Enabled = false;
            this.btnSendBroadcast.FlatAppearance.BorderSize = 0;
            this.btnSendBroadcast.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnSendBroadcast.Font = new System.Drawing.Font("Segoe UI", 9.5F, System.Drawing.FontStyle.Bold);
            this.btnSendBroadcast.ForeColor = System.Drawing.Color.White;
            this.btnSendBroadcast.Location = new System.Drawing.Point(1773, 16);
            this.btnSendBroadcast.Name = "btnSendBroadcast";
            this.btnSendBroadcast.Size = new System.Drawing.Size(169, 36);
            this.btnSendBroadcast.TabIndex = 2;
            this.btnSendBroadcast.Text = "Broadcast to All";
            this.btnSendBroadcast.UseVisualStyleBackColor = false;
            this.btnSendBroadcast.Click += new System.EventHandler(this.btnSendBroadcast_Click);
            // 
            // ServerForm
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(8F, 16F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(248)))), ((int)(((byte)(250)))), ((int)(((byte)(252)))));
            this.ClientSize = new System.Drawing.Size(1097, 624);
            this.Controls.Add(this.grpLogs);
            this.Controls.Add(this.grpClients);
            this.Controls.Add(this.pnlControls);
            this.Controls.Add(this.pnlHeader);
            this.Controls.Add(this.pnlBroadcast);
            this.MinimumSize = new System.Drawing.Size(935, 530);
            this.Name = "ServerForm";
            this.StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen;
            this.Text = "Taskify TCP Server - Real-Time Hub";
            this.Load += new System.EventHandler(this.ServerForm_Load);
            this.pnlHeader.ResumeLayout(false);
            this.pnlHeader.PerformLayout();
            this.pnlControls.ResumeLayout(false);
            this.pnlControls.PerformLayout();
            this.grpClients.ResumeLayout(false);
            this.grpLogs.ResumeLayout(false);
            this.pnlBroadcast.ResumeLayout(false);
            this.pnlBroadcast.PerformLayout();
            this.ResumeLayout(false);

        }
    }
}