using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace Task_Mangement
{
    public class NetworkPacketEventArgs : EventArgs
    {
        public string MessageType { get; set; }
        public string SenderName { get; set; }
        public int TargetUserId { get; set; }
        public string Title { get; set; }
        public string Details { get; set; }
        public DateTime ReceivedAt { get; set; } = DateTime.Now;
    }

    public static class NetworkClientManager
    {
        private static TcpClient _client;
        private static NetworkStream _stream;
        private static CancellationTokenSource _receiveCts;
        private static CancellationTokenSource _autoReconnectCts;
        private static readonly SemaphoreSlim _sendLock = new SemaphoreSlim(1, 1);
        private static readonly SemaphoreSlim _connectLock = new SemaphoreSlim(1, 1);
        private static readonly object _stateLock = new object();
        private static bool _autoReconnectEnabled = false;

        public static string ServerIp { get; private set; } = "127.0.0.1";
        public static int ServerPort { get; private set; } = 5000;
        public static bool IsConnected
        {
            get
            {
                lock (_stateLock)
                {
                    return _client != null && _client.Connected && _stream != null;
                }
            }
        }

        private static readonly List<string> _logs = new List<string>();
        public static List<string> GetLogsSnapshot()
        {
            lock (_logs)
            {
                return new List<string>(_logs);
            }
        }

        public static event Action<bool, string> ConnectionStatusChanged;
        public static event Action<string> LogAdded;
        public static event EventHandler<NetworkPacketEventArgs> MessageReceived;

        private static void AddLog(string entry)
        {
            string formatted = $"[{DateTime.Now:HH:mm:ss}] {entry}";
            lock (_logs)
            {
                _logs.Add(formatted);
                if (_logs.Count > 300)
                    _logs.RemoveAt(0);
            }
            LogAdded?.Invoke(formatted);
        }

        /// <summary>
        /// تفعيل الاتصال وإعادة الاتصال التلقائي في الخلفية بمجرد تسجيل الدخول
        /// </summary>
        public static void StartAutoReconnect(string ipAddress = null, int? port = null)
        {
            if (!string.IsNullOrWhiteSpace(ipAddress))
                ServerIp = ipAddress.Trim();
            if (port.HasValue && port.Value >= 1024 && port.Value <= 65535)
                ServerPort = port.Value;

            lock (_stateLock)
            {
                if (_autoReconnectEnabled && _autoReconnectCts != null && !_autoReconnectCts.IsCancellationRequested)
                    return;

                _autoReconnectEnabled = true;
                _autoReconnectCts?.Cancel();
                _autoReconnectCts?.Dispose();
                _autoReconnectCts = new CancellationTokenSource();
                _ = AutoReconnectLoopAsync(_autoReconnectCts.Token);
            }
        }

        public static void StopAutoReconnect()
        {
            lock (_stateLock)
            {
                _autoReconnectEnabled = false;
                try { _autoReconnectCts?.Cancel(); } catch { }
                try { _autoReconnectCts?.Dispose(); } catch { }
                _autoReconnectCts = null;
            }
        }

        private static async Task AutoReconnectLoopAsync(CancellationToken token)
        {
            while (!token.IsCancellationRequested)
            {
                try
                {
                    if (!IsConnected && DbHelper.CurrentUserID > 0)
                    {
                        await ConnectAsync(ServerIp, ServerPort, silent: true, timeoutMs: 900);
                    }

                    await Task.Delay(5000, token);
                }
                catch (OperationCanceledException)
                {
                    break;
                }
                catch
                {
                    try { await Task.Delay(5000, token); } catch { break; }
                }
            }
        }

        public static Task<(bool Success, string Message)> ConnectAsync(string ipAddress, int port)
        {
            return ConnectAsync(ipAddress, port, silent: false, timeoutMs: 4000);
        }

        public static async Task<(bool Success, string Message)> ConnectAsync(string ipAddress, int port, bool silent, int timeoutMs)
        {
            if (IsConnected)
                return (true, "Client is already connected to the server.");

            if (string.IsNullOrWhiteSpace(ipAddress))
                return (false, "Server IP address is required.");

            if (!IPAddress.TryParse(ipAddress.Trim(), out _) &&
                !ipAddress.Trim().Equals("localhost", StringComparison.OrdinalIgnoreCase))
            {
                return (false, "Invalid Server IP address format.");
            }

            if (port < 1024 || port > 65535)
                return (false, "Port number must be between 1024 and 65535.");

            string cleanIp = ipAddress.Trim().Equals("localhost", StringComparison.OrdinalIgnoreCase)
                ? "127.0.0.1"
                : ipAddress.Trim();

            await _connectLock.WaitAsync();
            try
            {
                if (IsConnected)
                    return (true, "Connected successfully.");

                TcpClient newClient = new TcpClient();
                try
                {
                    if (!silent)
                        AddLog($"Connecting to {cleanIp}:{port}...");

                    using (var timeoutCts = new CancellationTokenSource(TimeSpan.FromMilliseconds(timeoutMs)))
                    {
                        Task connectTask = newClient.ConnectAsync(cleanIp, port);
                        Task completed = await Task.WhenAny(connectTask, Task.Delay(Timeout.Infinite, timeoutCts.Token));
                        if (completed != connectTask)
                        {
                            newClient.Close();
                            throw new SocketException((int)SocketError.TimedOut);
                        }
                        await connectTask;
                    }

                    lock (_stateLock)
                    {
                        _client = newClient;
                        _stream = newClient.GetStream();
                        ServerIp = cleanIp;
                        ServerPort = port;
                        _receiveCts = new CancellationTokenSource();
                    }

                    AddLog($"[CONNECTED] Connected to Taskify Server at {cleanIp}:{port}");
                    ConnectionStatusChanged?.Invoke(true, $"Connected ({cleanIp}:{port})");

                    _ = ReceiveLoopAsync(_receiveCts.Token);

                    string userName = string.IsNullOrWhiteSpace(DbHelper.CurrentFullName)
                        ? (DbHelper.CurrentUsername ?? "User")
                        : DbHelper.CurrentFullName;

                    await SendRawAsync($"LOGIN|{userName}|{DbHelper.CurrentUserID}|Client Online|User logged in");

                    // تفعيل إعادة الاتصال التلقائي مستقبلاً على نفس الـ IP والبورت
                    StartAutoReconnect(cleanIp, port);

                    return (true, "Connected successfully.");
                }
                catch (SocketException ex)
                {
                    try { newClient.Close(); } catch { }
                    string err = $"Connection failed ({ex.SocketErrorCode}): Make sure TaskifyServer is running on {cleanIp}:{port}.";
                    if (!silent)
                    {
                        AddLog($"[CONNECTION FAILED] {err}");
                        ConnectionStatusChanged?.Invoke(false, "Disconnected");
                    }
                    return (false, err);
                }
                catch (Exception ex)
                {
                    try { newClient.Close(); } catch { }
                    string err = "Network error: " + ex.Message;
                    if (!silent)
                    {
                        AddLog($"[NETWORK ERROR] {err}");
                        ConnectionStatusChanged?.Invoke(false, "Disconnected");
                    }
                    return (false, err);
                }
            }
            finally
            {
                _connectLock.Release();
            }
        }

        public static async Task<bool> SendEventAsync(string eventType, int targetUserId, string title, string details)
        {
            if (!IsConnected)
            {
                // محاولة اتصال سريعة في الخلفية قبل البث إذا لم يكن متصلاً
                await ConnectAsync(ServerIp, ServerPort, silent: true, timeoutMs: 600);
                if (!IsConnected) return false;
            }

            string senderName = string.IsNullOrWhiteSpace(DbHelper.CurrentFullName)
                ? (DbHelper.CurrentUsername ?? "Team Member")
                : DbHelper.CurrentFullName;

            string safeSender = senderName.Replace("|", "/").Replace("\n", " ").Replace("\r", "");
            string safeTitle = (title ?? "").Replace("|", "/").Replace("\n", " ").Replace("\r", "");
            string safeDetails = (details ?? "").Replace("|", "/").Replace("\n", " ").Replace("\r", "");

            string packet = $"{eventType}|{safeSender}|{targetUserId}|{safeTitle}|{safeDetails}";
            return await SendRawAsync(packet);
        }

        public static async Task<bool> SendRawAsync(string payload)
        {
            NetworkStream streamRef;
            lock (_stateLock)
            {
                if (_client == null || !_client.Connected || _stream == null)
                    return false;
                streamRef = _stream;
            }

            byte[] data = Encoding.UTF8.GetBytes(payload + "\n");
            await _sendLock.WaitAsync();
            try
            {
                await streamRef.WriteAsync(data, 0, data.Length);
                await streamRef.FlushAsync();
                AddLog($"[SENT] {payload}");
                return true;
            }
            catch (Exception ex)
            {
                AddLog($"[SEND ERROR] Failed to transmit message: {ex.Message}");
                Disconnect("Connection lost while sending data.", stopAutoReconnect: false);
                return false;
            }
            finally
            {
                _sendLock.Release();
            }
        }

        private static async Task ReceiveLoopAsync(CancellationToken token)
        {
            byte[] buffer = new byte[4096];
            StringBuilder frameBuffer = new StringBuilder();

            try
            {
                while (!token.IsCancellationRequested && IsConnected)
                {
                    NetworkStream streamRef;
                    lock (_stateLock)
                    {
                        streamRef = _stream;
                    }
                    if (streamRef == null) break;

                    int bytesRead = await streamRef.ReadAsync(buffer, 0, buffer.Length, token);
                    if (bytesRead == 0)
                    {
                        Disconnect("Server closed the connection.", stopAutoReconnect: false);
                        return;
                    }

                    string chunk = Encoding.UTF8.GetString(buffer, 0, bytesRead);
                    frameBuffer.Append(chunk);

                    string accumulated = frameBuffer.ToString();
                    int newlineIndex;
                    while ((newlineIndex = accumulated.IndexOf('\n')) >= 0)
                    {
                        string rawLine = accumulated.Substring(0, newlineIndex).Trim();
                        accumulated = accumulated.Substring(newlineIndex + 1);

                        if (!string.IsNullOrEmpty(rawLine))
                        {
                            HandleServerPacket(rawLine);
                        }
                    }

                    frameBuffer.Clear();
                    frameBuffer.Append(accumulated);
                }
            }
            catch (OperationCanceledException)
            {
            }
            catch (IOException)
            {
                if (!token.IsCancellationRequested)
                    Disconnect("Disconnected unexpectedly from server.", stopAutoReconnect: false);
            }
            catch (SocketException ex)
            {
                if (!token.IsCancellationRequested)
                    Disconnect($"Socket error ({ex.SocketErrorCode}).", stopAutoReconnect: false);
            }
            catch (Exception ex)
            {
                if (!token.IsCancellationRequested)
                    Disconnect($"Receive error: {ex.Message}", stopAutoReconnect: false);
            }
        }

        private static void HandleServerPacket(string rawLine)
        {
            AddLog($"[RECEIVED] {rawLine}");

            string[] parts = rawLine.Split(new[] { '|' }, 5);
            string msgType = parts.Length > 0 ? parts[0].Trim() : "INFO";
            string sender = parts.Length > 1 ? parts[1].Trim() : "Server";
            int targetId = 0;
            if (parts.Length > 2) int.TryParse(parts[2].Trim(), out targetId);
            string title = parts.Length > 3 ? parts[3].Trim() : "Network Update";
            string details = parts.Length > 4 ? parts[4].Trim() : "";

            if (msgType.Equals("ACK", StringComparison.OrdinalIgnoreCase) ||
                msgType.Equals("WELCOME", StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            MessageReceived?.Invoke(null, new NetworkPacketEventArgs
            {
                MessageType = msgType,
                SenderName = sender,
                TargetUserId = targetId,
                Title = title,
                Details = details,
                ReceivedAt = DateTime.Now
            });
        }

        public static void Disconnect(string reason = "Disconnected by user.", bool stopAutoReconnect = true)
        {
            if (stopAutoReconnect)
            {
                StopAutoReconnect();
            }

            CancellationTokenSource ctsToDispose = null;
            NetworkStream streamToClose = null;
            TcpClient clientToClose = null;
            bool wasConnected = false;

            lock (_stateLock)
            {
                if (_client != null || _stream != null)
                {
                    wasConnected = true;
                    ctsToDispose = _receiveCts;
                    streamToClose = _stream;
                    clientToClose = _client;
                    _receiveCts = null;
                    _stream = null;
                    _client = null;
                }
            }

            if (!wasConnected) return;

            try { ctsToDispose?.Cancel(); } catch { }
            try { streamToClose?.Close(); } catch { }
            try { clientToClose?.Close(); } catch { }
            try { ctsToDispose?.Dispose(); } catch { }

            AddLog($"[DISCONNECTED] {reason}");
            ConnectionStatusChanged?.Invoke(false, "Disconnected");
        }
    }
}