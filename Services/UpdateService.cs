using System;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Runtime.Versioning;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using SmartDeployTool.Constants;
using SmartDeployTool.Helpers;
using SmartDeployTool.Models;

namespace SmartDeployTool.Services
{
    public interface IUpdateService
    {
        string CurrentVersion { get; }
        string OldVersionBackupName { get; }
        event EventHandler<DownloadProgressEventArgs>? DownloadProgressChanged;
        event EventHandler<string>? UpdateError;
        Task<UpdateInfo?> CheckForUpdateAsync();
        bool IsNewerVersion(string latest, string current);
        Task<bool> DownloadUpdateAsync(string downloadUrl, string savePath, string? expectedSha256 = null, CancellationToken cancellationToken = default);
        bool InstallUpdate(string zipPath);
        void OpenReleasePage();
        bool HasOldBackup();
        void DeleteOldBackup();
    }

    [SupportedOSPlatform("windows")]
    public partial class UpdateService : IUpdateService, IDisposable
    {
        private readonly HttpClient _httpClient;
        private readonly ILogService _logService;
        private readonly IAppConfigProvider _appConfigProvider;
        private readonly string _giteeRepo;
        private readonly string _apiBaseUrl;
        private readonly string _releaseUrlTemplate;
        private readonly string _defaultReleaseNotes;

        public string CurrentVersion { get; }
        public string OldVersionBackupName => AppConstants.Update.OldBackupSuffix;

        private readonly object _updateInfoLock = new();
        private string _updateInfoUrl = "";
        public string UpdateInfoUrl
        {
            get { lock (_updateInfoLock) { return _updateInfoUrl; } }
            private set { lock (_updateInfoLock) { _updateInfoUrl = value; } }
        }

        public event EventHandler<DownloadProgressEventArgs>? DownloadProgressChanged;
        public event EventHandler<string>? UpdateError;

        public UpdateService(HttpClient httpClient, ILogService logService, IAppConfigProvider appConfigProvider)
        {
            _httpClient = httpClient;
            _logService = logService;
            _appConfigProvider = appConfigProvider;
            _giteeRepo = appConfigProvider.GiteeRepo;
            _apiBaseUrl = appConfigProvider.ApiBaseUrl;
            _releaseUrlTemplate = appConfigProvider.ReleaseUrlTemplate;
            _defaultReleaseNotes = appConfigProvider.DefaultReleaseNotes;

            _httpClient.DefaultRequestHeaders.Add("User-Agent", appConfigProvider.UserAgent);
            _httpClient.Timeout = TimeSpan.FromMinutes(appConfigProvider.HttpTimeoutMinutes);

            CurrentVersion = AppVersion.Version;
        }

        public async Task<UpdateInfo?> CheckForUpdateAsync()
        {
            try
            {
                _logService.LogInfo($"正在检查更新，当前版本: v{CurrentVersion}");
                var url = $"{_apiBaseUrl}/repos/{_giteeRepo}/releases/latest";
                var response = await _httpClient.GetStringAsync(url).ConfigureAwait(false);
                var release = JsonSerializer.Deserialize<GiteeRelease>(response);

                if (release == null || release.Assets == null)
                    return null;

                var latestVersion = release.TagName?.TrimStart('v') ?? "0.0.0";

                var updateInfo = new UpdateInfo
                {
                    Version = latestVersion,
                    ReleaseNotes = release.Body ?? _defaultReleaseNotes,
                    DownloadUrl = "",
                    ReleaseDate = release.PublishedAt,
                    ReleaseName = release.Name ?? $"v{latestVersion}"
                };

                UpdateInfoUrl = release.HtmlUrl ?? "";

                if (IsNewerVersion(latestVersion, CurrentVersion))
                {
                    var asset = release.Assets.FirstOrDefault(a =>
                        a.Name?.EndsWith(".zip", StringComparison.OrdinalIgnoreCase) == true ||
                        a.Name?.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) == true);

                    if (asset?.BrowserDownloadUrl != null)
                    {
                        updateInfo.DownloadUrl = asset.BrowserDownloadUrl;
                        _logService.LogInfo($"发现新版本: v{latestVersion}");
                        return updateInfo;
                    }
                }

                _logService.LogInfo($"当前已是最新版本: v{CurrentVersion}");
                return updateInfo;
            }
            catch (Exception ex)
            {
                _logService.LogError($"检查更新失败: {ex.Message}");
                UpdateError?.Invoke(this, $"检查更新失败: {ex.Message}");
                return null;
            }
        }

        public bool IsNewerVersion(string latest, string current)
        {
            try
            {
                var latestParts = ParseVersionParts(latest);
                var currentParts = ParseVersionParts(current);

                for (int i = 0; i < Math.Max(latestParts.Length, currentParts.Length); i++)
                {
                    var latestPart = i < latestParts.Length ? latestParts[i] : 0;
                    var currentPart = i < currentParts.Length ? currentParts[i] : 0;

                    if (latestPart > currentPart) return true;
                    if (latestPart < currentPart) return false;
                }

                return false;
            }
            catch (Exception ex)
            {
                _logService?.LogWarning($"版本比较失败: {ex.Message}");
                return false;
            }
        }

        private static int[] ParseVersionParts(string version)
        {
            return version.Split('.').Select(p =>
            {
                var span = p.AsSpan();
                var numEnd = 0;
                while (numEnd < span.Length && char.IsDigit(span[numEnd])) numEnd++;
                return numEnd > 0 && int.TryParse(span[..numEnd], out var n) ? n : 0;
            }).ToArray();
        }

        public void OpenReleasePage()
        {
            var url = !string.IsNullOrEmpty(UpdateInfoUrl)
                ? _updateInfoUrl
                : string.Format(_releaseUrlTemplate, _giteeRepo);

            ProcessHelper.StartShellProcess(url);
        }

        public bool HasOldBackup()
        {
            var currentDir = AppDomain.CurrentDomain.BaseDirectory;
            var oldBackup = Path.Combine(currentDir, OldVersionBackupName);
            return File.Exists(oldBackup);
        }

        public void DeleteOldBackup()
        {
            try
            {
                var currentDir = AppDomain.CurrentDomain.BaseDirectory;
                var oldBackup = Path.Combine(currentDir, OldVersionBackupName);
                if (File.Exists(oldBackup))
                {
                    File.Delete(oldBackup);
                    _logService.LogInfo("已删除旧版本备份文件");
                }
            }
            catch (Exception ex)
            {
                _logService.LogError($"删除旧版本备份失败: {ex.Message}");
            }
        }

        private bool _disposed;

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
            _httpClient.Dispose();
            GC.SuppressFinalize(this);
        }
    }
}
