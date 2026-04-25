using System;
using System.Threading.Tasks;

namespace SmartDeployTool.Services
{
    public interface IServerConnectionService
    {
        bool IsConnected { get; }
        string StatusText { get; }
        string StatusColor { get; }
        event EventHandler? ConnectionStateChanged;
        Task RefreshAsync();
    }

    public class ServerConnectionService : IServerConnectionService
    {
        private readonly INetworkConfigService? _networkService;
        private readonly ILogService _logService;
        private readonly object _statusLock = new();
        private bool _isConnected;
        private string _statusText = "检测中...";
        private string _statusColor = "#FFA500";

        public bool IsConnected
        {
            get { lock (_statusLock) { return _isConnected; } }
        }
        public string StatusText
        {
            get { lock (_statusLock) { return _statusText; } }
        }
        public string StatusColor
        {
            get { lock (_statusLock) { return _statusColor; } }
        }

        public event EventHandler? ConnectionStateChanged;

        public ServerConnectionService(INetworkConfigService? networkService, ILogService logService)
        {
            _networkService = networkService;
            _logService = logService;
        }

        public async Task RefreshAsync()
        {
            if (_networkService == null)
            {
                UpdateStatus(false, "离线模式", "#FF9800");
                return;
            }

            UpdateStatus(false, "连接中...", "#FFA500");

            try
            {
                var connected = await _networkService.CheckServerConnectionAsync().ConfigureAwait(false);
                if (connected)
                {
                    UpdateStatus(true, "已连接服务器", "#10B981");
                }
                else
                {
                    UpdateStatus(false, "离线模式", "#FF9800");
                }
            }
            catch (Exception ex)
            {
                _logService.LogError($"服务器连接检查失败: {ex.Message}");
                UpdateStatus(false, "连接失败", "#EF4444");
            }
        }

        private void UpdateStatus(bool connected, string text, string color)
        {
            lock (_statusLock)
            {
                _isConnected = connected;
                _statusText = text;
                _statusColor = color;
            }
            ConnectionStateChanged?.Invoke(this, EventArgs.Empty);
        }
    }
}
