using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace TaskifyServer
{
    public partial class ServerForm : Form
    {
        private TcpListener _listener;
        private CancellationTokenSource _serverCts;
        private bool _isRunning = false;
        private int _clientCounter = 0;

        // المورد المشترك المحمي بـ lock (البند 7 و 18)
        private readonly List<ClientSession> _connectedClients = new List<ClientSession>();
        private readonly object _clientsLock = new object();

        private readonly Dictionary<string, string> _pendingOtps = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);


        private class ClientSession
        {
            public int SessionId { get; set; }
            public int UserId { get; set; }
            public string UserName { get; set; } = "Guest";
            public string RemoteEndPoint { get; set; }
            public TcpClient TcpClient { get; set; }
            public NetworkStream Stream { get; set; }
            public SemaphoreSlim WriteLock { get; } = new SemaphoreSlim(1, 1);

            public override string ToString()
            {
                return $"#{SessionId} | {UserName} (ID:{UserId}) [{RemoteEndPoint}]";
            }
        }

        public ServerForm()
        {
            InitializeComponent();
        }



        private void btnStartServer_Click(object sender, EventArgs e)
        {
            if (_isRunning)
            {
                MessageBox.Show("Server is already running.", "Server Active", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            if (!int.TryParse(txtPort.Text.Trim(), out int port) || port < 1024 || port > 65535)
            {
                MessageBox.Show("Please enter a valid TCP Port number between 1024 and 65535.", "Invalid Port", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                txtPort.Focus();
                return;
            }

            try
            {
                _serverCts = new CancellationTokenSource();
                _listener = new TcpListener(IPAddress.Any, port);
                _listener.Start();
                _isRunning = true;

                UpdateServerUiState(running: true, port: port);
                AppendLog($"[SERVER STARTED] Listening on 127.0.0.1:{port} (IPAddress.Any)...");

                // بدء حلقة قبول العملاء في الخلفية بدون تجميد الواجهة
                _ = AcceptClientsLoopAsync(_serverCts.Token);
            }
            catch (SocketException ex)
            {
                _isRunning = false;
                UpdateServerUiState(running: false, port: port);
                AppendLog($"[ERROR] Failed to start server on port {port}: {ex.Message}");
                MessageBox.Show($"Could not start server on port {port} (Port may already be in use).\n{ex.Message}", "Socket Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            catch (Exception ex)
            {
                _isRunning = false;
                UpdateServerUiState(running: false, port: port);
                AppendLog($"[ERROR] Unexpected startup error: {ex.Message}");
                MessageBox.Show("Error starting server: " + ex.Message, "Server Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private async Task AcceptClientsLoopAsync(CancellationToken token)
        {
            try
            {
                while (!token.IsCancellationRequested && _isRunning)
                {
                    TcpClient tcpClient = await _listener.AcceptTcpClientAsync();
                    tcpClient.NoDelay = true;

                    int sessionId = Interlocked.Increment(ref _clientCounter);
                    string remoteEp = tcpClient.Client.RemoteEndPoint?.ToString() ?? "Unknown";

                    var session = new ClientSession
                    {
                        SessionId = sessionId,
                        RemoteEndPoint = remoteEp,
                        TcpClient = tcpClient,
                        Stream = tcpClient.GetStream()
                    };

                    lock (_clientsLock)
                    {
                        _connectedClients.Add(session);
                    }

                    RefreshConnectedClientsList();
                    AppendLog($"[CLIENT CONNECTED] Session #{sessionId} from {remoteEp}");

                    // معالجة كل عميل في Task مستقل تماماً (Multi-Client Server - البند 17)
                    _ = HandleSingleClientAsync(session, token);
                }
            }
            catch (ObjectDisposedException)
            {
                // متوقع عند إيقاف TcpListener.Stop()
            }
            catch (SocketException ex) when (!_isRunning || token.IsCancellationRequested)
            {
                AppendLog($"[INFO] Listener stopped ({ex.SocketErrorCode}).");
            }
            catch (Exception ex)
            {
                if (_isRunning && !token.IsCancellationRequested)
                    AppendLog($"[NETWORK ERROR] Accept loop error: {ex.Message}");
            }
        }

        private async Task HandleSingleClientAsync(ClientSession session, CancellationToken token)
        {
            byte[] buffer = new byte[4096];
            StringBuilder frameBuffer = new StringBuilder();

            try
            {
                // إرسال رسالة ترحيب وتأكيد اتصال للعميل فور اتصاله
                await SendToSingleClientAsync(session, $"WELCOME|Server|0|Connected|Welcome to Taskify Server (Session #{session.SessionId})");

                // حلقة استقبال مستمرة طوال فترة الاتصال (البند 15)
                while (!token.IsCancellationRequested && session.TcpClient.Connected)
                {
                    int bytesRead = await session.Stream.ReadAsync(buffer, 0, buffer.Length, token);

                    // إذا رجعت ReadAsync بصفر فهذا يعني أن العميل أغلق الاتصال من طرفه
                    if (bytesRead == 0)
                        break;

                    string chunk = Encoding.UTF8.GetString(buffer, 0, bytesRead);
                    frameBuffer.Append(chunk);

                    // Message Framing: استخراج الرسائل المكتملة المفصولة بـ \n
                    string accumulated = frameBuffer.ToString();
                    int newlineIndex;
                    while ((newlineIndex = accumulated.IndexOf('\n')) >= 0)
                    {
                        string rawLine = accumulated.Substring(0, newlineIndex).Trim();
                        accumulated = accumulated.Substring(newlineIndex + 1);

                        if (!string.IsNullOrEmpty(rawLine))
                        {
                            await ProcessIncomingMessageAsync(session, rawLine);
                        }
                    }

                    frameBuffer.Clear();
                    frameBuffer.Append(accumulated);
                }
            }
            catch (OperationCanceledException)
            {
                // تم إيقاف السيرفر
            }
            catch (IOException)
            {
                AppendLog($"[DISCONNECTED] Session #{session.SessionId} ({session.UserName}) connection lost unexpectedly.");
            }
            catch (SocketException ex)
            {
                AppendLog($"[SOCKET ERROR] Session #{session.SessionId}: {ex.Message}");
            }
            catch (Exception ex)
            {
                AppendLog($"[ERROR] Client #{session.SessionId} handler error: {ex.Message}");
            }
            finally
            {
                RemoveAndCleanupClient(session);
            }
        }

        private async Task ProcessIncomingMessageAsync(ClientSession sender, string message)
        {


            // تنسيق الرسالة: TYPE|SENDER_NAME|TARGET_USER_ID|TITLE|DETAILS
            string[] parts = message.Split(new[] { '|' }, 5);
            string msgType = parts.Length > 0 ? parts[0].Trim() : "UNKNOWN";
            string senderName = parts.Length > 1 ? parts[1].Trim() : sender.UserName;
            int targetUserId = 0;
            if (parts.Length > 2) int.TryParse(parts[2].Trim(), out targetUserId);
            string title = parts.Length > 3 ? parts[3].Trim() : "Notification";
            string details = parts.Length > 4 ? parts[4].Trim() : "";

            if (msgType.Equals("LOGIN", StringComparison.OrdinalIgnoreCase))
            {
                sender.UserId = targetUserId;
                sender.UserName = string.IsNullOrWhiteSpace(senderName) ? $"User_{targetUserId}" : senderName;

                RefreshConnectedClientsList();
                AppendLog($"[IDENTIFIED] Session #{sender.SessionId} is {sender.UserName} (UserID={sender.UserId})");

                await SendToSingleClientAsync(sender, $"ACK|Server|{sender.UserId}|Registered|Authenticated as {sender.UserName}");
                return;
            }

            if (msgType.Equals("OTP_REQUEST", StringComparison.OrdinalIgnoreCase))
            {
                string email = senderName.Trim();
                string otpCode = new Random().Next(100000, 999999).ToString();

                lock (_clientsLock)
                {
                    _pendingOtps[email] = otpCode;
                }

                AppendLog($"[OTP GENERATED] Code for {email} is: {otpCode}");
                await SendToSingleClientAsync(sender, $"OTP_SENT|Server|0|{email}|{otpCode}");
                return;
            }

            if (msgType.Equals("OTP_VERIFY", StringComparison.OrdinalIgnoreCase))
            {
                string email = senderName.Trim();
                string enteredCode = details.Trim();
                bool isValid = false;

                lock (_clientsLock)
                {
                    if (_pendingOtps.TryGetValue(email, out string savedCode) && savedCode == enteredCode)
                    {
                        isValid = true;
                        _pendingOtps.Remove(email);
                    }
                }

                string status = isValid ? "VALID" : "INVALID";
                AppendLog($"[OTP VERIFY] {email} -> {status}");
                await SendToSingleClientAsync(sender, $"OTP_RESULT|Server|0|{email}|{status}");
                return;
            }

            AppendLog($"[RECEIVED] From {sender.UserName} -> {msgType}: {title} ({details})");

            // إرسال تأكيد استلام للعميل المُرسل (Bidirectional Request/Reply - البند 14)
            await SendToSingleClientAsync(sender, $"ACK|Server|{sender.UserId}|Delivered|Server processed {msgType}");

            // بث أو توجيه الحدث لباقي العملاء المتصلين (البند 19)
            if (targetUserId > 0)
            {
                await SendToTargetUserAsync(targetUserId, sender.SessionId, message);
            }
            else
            {
                await BroadcastToOtherClientsAsync(sender.SessionId, message);
            }
        }

        private async Task SendToSingleClientAsync(ClientSession client, string payload)
        {
            if (client == null || client.TcpClient == null || !client.TcpClient.Connected) return;

            byte[] data = Encoding.UTF8.GetBytes(payload + "\n");
            await client.WriteLock.WaitAsync();
            try
            {
                if (client.TcpClient.Connected && client.Stream != null)
                {
                    await client.Stream.WriteAsync(data, 0, data.Length);
                    await client.Stream.FlushAsync();
                }
            }
            catch
            {
                // سيتم تنظيف العميل تلقائياً في حلقة القراءة
            }
            finally
            {
                client.WriteLock.Release();
            }
        }

        private async Task SendToTargetUserAsync(int targetUserId, int excludeSessionId, string payload)
        {
            List<ClientSession> targets;
            lock (_clientsLock)
            {
                targets = _connectedClients
                    .Where(c => c.SessionId != excludeSessionId && c.UserId == targetUserId)
                    .ToList();
            }

            foreach (var target in targets)
            {
                await SendToSingleClientAsync(target, payload);
            }

            if (targets.Count > 0)
            {
                AppendLog($"[ROUTED] Delivered notification to UserID={targetUserId} ({targets.Count} active session(s)).");
            }
            else
            {
                // إذا كان العضو المستهدف غير متصل حالياً، نبث الإشارة لباقي أعضاء الفريق المتصلين لتحديث لوحاتهم
                await BroadcastToOtherClientsAsync(excludeSessionId, payload);
            }
        }

        private async Task BroadcastToOtherClientsAsync(int excludeSessionId, string payload)
        {
            List<ClientSession> recipients;
            lock (_clientsLock)
            {
                recipients = _connectedClients
                    .Where(c => c.SessionId != excludeSessionId)
                    .ToList();
            }

            foreach (var client in recipients)
            {
                await SendToSingleClientAsync(client, payload);
            }

            AppendLog($"[BROADCAST] Relayed update to {recipients.Count} connected client(s).");
        }

        private async void btnSendBroadcast_Click(object sender, EventArgs e)
        {
            if (!_isRunning)
            {
                MessageBox.Show("Start the server first before broadcasting.", "Server Stopped", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            string text = txtBroadcastMessage.Text.Trim();
            if (string.IsNullOrWhiteSpace(text))
            {
                MessageBox.Show("Please enter a broadcast message.", "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                txtBroadcastMessage.Focus();
                return;
            }

            List<ClientSession> allClients;
            lock (_clientsLock)
            {
                allClients = _connectedClients.ToList();
            }

            if (allClients.Count == 0)
            {
                MessageBox.Show("No clients are currently connected.", "No Clients", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            string packet = $"SERVER_BROADCAST|Server Admin|0|Server Announcement|{text}";
            btnSendBroadcast.Enabled = false;

            try
            {
                foreach (var client in allClients)
                {
                    await SendToSingleClientAsync(client, packet);
                }

                AppendLog($"[ADMIN BROADCAST] Sent to {allClients.Count} client(s): \"{text}\"");
                txtBroadcastMessage.Clear();
            }
            finally
            {
                if (!this.IsDisposed && _isRunning)
                    btnSendBroadcast.Enabled = true;
            }
        }

        private void RemoveAndCleanupClient(ClientSession session)
        {
            bool removed;
            lock (_clientsLock)
            {
                removed = _connectedClients.Remove(session);
            }

            try { session.Stream?.Close(); } catch { }
            try { session.TcpClient?.Close(); } catch { }
            try { session.WriteLock?.Dispose(); } catch { }

            if (removed)
            {
                RefreshConnectedClientsList();
                AppendLog($"[CLIENT DISCONNECTED] Session #{session.SessionId} ({session.UserName}) removed.");
            }
        }

        private void btnStopServer_Click(object sender, EventArgs e)
        {
            StopServerGracefully();
        }

        private void StopServerGracefully()
        {
            if (!_isRunning) return;

            _isRunning = false;
            try { _serverCts?.Cancel(); } catch { }
            try { _listener?.Stop(); } catch { }

            List<ClientSession> toClose;
            lock (_clientsLock)
            {
                toClose = _connectedClients.ToList();
                _connectedClients.Clear();
            }

            foreach (var client in toClose)
            {
                try { client.Stream?.Close(); } catch { }
                try { client.TcpClient?.Close(); } catch { }
                try { client.WriteLock?.Dispose(); } catch { }
            }

            try { _serverCts?.Dispose(); } catch { }
            _serverCts = null;

            RefreshConnectedClientsList();
            UpdateServerUiState(running: false, port: 0);
            AppendLog("[SERVER STOPPED] Listener closed and all active client sessions released.");
        }

        private void UpdateServerUiState(bool running, int port)
        {
            if (this.IsDisposed || !this.IsHandleCreated) return;
            if (this.InvokeRequired)
            {
                this.Invoke(new Action(() => UpdateServerUiState(running, port)));
                return;
            }

            txtPort.Enabled = !running;
            btnStartServer.Enabled = !running;
            btnStopServer.Enabled = running;
            btnSendBroadcast.Enabled = running;

            if (running)
            {
                lblServerStatus.Text = $"● Listening on Port {port}";
                lblServerStatus.BackColor = Color.FromArgb(22, 163, 74);
            }
            else
            {
                lblServerStatus.Text = "● Status: Stopped";
                lblServerStatus.BackColor = Color.FromArgb(220, 38, 38);
            }
        }

        private void RefreshConnectedClientsList()
        {
            if (this.IsDisposed || !this.IsHandleCreated) return;
            if (this.InvokeRequired)
            {
                this.BeginInvoke(new Action(RefreshConnectedClientsList));
                return;
            }

            List<string> items;
            lock (_clientsLock)
            {
                items = _connectedClients.Select(c => c.ToString()).ToList();
            }

            lstConnectedClients.BeginUpdate();
            lstConnectedClients.Items.Clear();
            foreach (string item in items)
                lstConnectedClients.Items.Add(item);
            lstConnectedClients.EndUpdate();

            grpClients.Text = $"Connected Clients ({items.Count})";
        }


        private void AppendLog(string message)
        {
            if (this.IsDisposed || !this.IsHandleCreated) return;
            if (this.InvokeRequired)
            {
                this.BeginInvoke(new Action(() => AppendLog(message)));
                return;
            }

            string entry = $"[{DateTime.Now:HH:mm:ss}] {message}";
            lstServerLogs.Items.Add(entry);
            lstServerLogs.TopIndex = lstServerLogs.Items.Count - 1;
        }

        private void btnClearLogs_Click(object sender, EventArgs e)
        {
            lstServerLogs.Items.Clear();
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            StopServerGracefully();
            base.OnFormClosing(e);
        }

        private void ServerForm_Load(object sender, EventArgs e)
        {
            txtBroadcastMessage.KeyDown += (s, ev) =>
            {
                if (ev.KeyCode == Keys.Enter)
                {
                    ev.SuppressKeyPress = true;
                    if (btnSendBroadcast.Enabled)
                        btnSendBroadcast_Click(btnSendBroadcast, EventArgs.Empty);
                }
            };

            if (!_isRunning)
            {
                btnStartServer_Click(btnStartServer, EventArgs.Empty);
            }
        }
    }

}