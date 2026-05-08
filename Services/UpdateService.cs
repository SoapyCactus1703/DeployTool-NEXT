using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Runtime.Versioning;
using System.Security.Cryptography;
using SmartDeployTool.Constants;
using SmartDeployTool.Helpers;
using System.Linq;
using System.Net.Http;
using System.Reflection;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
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
    public class UpdateService : IUpdateService, IDisposable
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

        public async Task<bool> DownloadUpdateAsync(string downloadUrl, string savePath, string? expectedSha256 = null, CancellationToken cancellationToken = default)
        {
            try
            {
                _logService.LogInfo($"开始下载更新: {downloadUrl}");
                
                var directory = Path.GetDirectoryName(savePath);
                if (!string.IsNullOrEmpty(directory) && !Directory.Exists(directory))
                {
                    Directory.CreateDirectory(directory);
                }

                using var response = await _httpClient.GetAsync(downloadUrl, HttpCompletionOption.ResponseHeadersRead, cancellationToken).ConfigureAwait(false);
                response.EnsureSuccessStatusCode();

                var totalBytes = response.Content.Headers.ContentLength ?? -1L;
                var canReportProgress = totalBytes != -1;

                await using var contentStream = await response.Content.ReadAsStreamAsync(cancellationToken).ConfigureAwait(false);
                using var fileStream = new FileStream(savePath, FileMode.Create, FileAccess.Write, FileShare.None, 65536, true);

                var buffer = new byte[65536];
                var totalBytesRead = 0L;
                int bytesRead;

                while ((bytesRead = await contentStream.ReadAsync(buffer, cancellationToken).ConfigureAwait(false)) > 0)
                {
                    await fileStream.WriteAsync(buffer.AsMemory(0, bytesRead), cancellationToken).ConfigureAwait(false);
                    totalBytesRead += bytesRead;

                    if (canReportProgress)
                    {
                        var progress = (double)totalBytesRead / totalBytes * 100;
                        DownloadProgressChanged?.Invoke(this, new DownloadProgressEventArgs
                        {
                            BytesReceived = totalBytesRead,
                            TotalBytes = totalBytes,
                            ProgressPercentage = progress
                        });
                    }
                }

                fileStream.Close();

                if (!string.IsNullOrEmpty(expectedSha256))
                {
                    _logService.LogInfo("正在验证下载文件完整性...");
                    var isValid = await VerifyDownloadIntegrityAsync(savePath, expectedSha256).ConfigureAwait(false);
                    if (!isValid)
                    {
                        _logService.LogError($"文件完整性校验失败！预期SHA256: {expectedSha256}");
                        try { File.Delete(savePath); } catch (Exception ex)
                        { _logService?.LogWarning($"删除损坏文件失败: {savePath}, {ex.Message}"); }
                        UpdateError?.Invoke(this, "下载文件完整性校验失败，文件可能已被篡改或下载不完整。已删除损坏文件。");
                        return false;
                    }
                    _logService.LogInfo("文件完整性校验通过");
                }

                _logService.LogInfo($"更新下载完成: {savePath}");
                return true;
            }
            catch (OperationCanceledException)
            {
                _logService.LogWarning("更新下载已取消");
                return false;
            }
            catch (Exception ex)
            {
                _logService.LogError($"下载更新失败: {ex.Message}");
                UpdateError?.Invoke(this, $"下载更新失败: {ex.Message}");
                return false;
            }
        }

        private async Task<bool> VerifyDownloadIntegrityAsync(string filePath, string expectedHash)
        {
            try
            {
                using var sha256 = SHA256.Create();
                await using var stream = File.OpenRead(filePath);
                var hashBytes = await sha256.ComputeHashAsync(stream).ConfigureAwait(false);
                var actualHash = Convert.ToHexString(hashBytes).ToLowerInvariant();
                return actualHash == expectedHash.ToLowerInvariant();
            }
            catch (Exception ex)
            {
                _logService.LogError($"校验文件完整性时出错: {ex.Message}");
                return false;
            }
        }

        public bool InstallUpdate(string zipPath)
        {
            if (string.IsNullOrEmpty(zipPath) || !File.Exists(zipPath))
                throw new ArgumentException("无效的更新包路径", nameof(zipPath));

            var extension = Path.GetExtension(zipPath);
            if (!extension.Equals(".zip", StringComparison.OrdinalIgnoreCase) &&
                !extension.Equals(".exe", StringComparison.OrdinalIgnoreCase))
                throw new ArgumentException("更新包格式无效", nameof(zipPath));

            string? tempDir = null;
            try
            {
                _logService.LogInfo("开始安装更新...");
                
                var currentExePath = Environment.ProcessPath ?? throw new InvalidOperationException("无法确定当前程序路径");
                var currentDir = Path.GetDirectoryName(currentExePath) ?? AppDomain.CurrentDomain.BaseDirectory;
                var exeName = Path.GetFileName(currentExePath);
                var currentExe = currentExePath;
                var oldBackup = Path.Combine(currentDir, OldVersionBackupName);
                
                tempDir = Path.Combine(Path.GetTempPath(), $"{AppConstants.Update.UpdateTempPrefix}{Guid.NewGuid():N}");
                Directory.CreateDirectory(tempDir);

                if (zipPath.EndsWith(".zip", StringComparison.OrdinalIgnoreCase))
                {
                    ZipFile.ExtractToDirectory(zipPath, tempDir);
                }
                else
                {
                    File.Copy(zipPath, Path.Combine(tempDir, exeName));
                }

                var newExePath = Path.Combine(tempDir, exeName);
                if (!File.Exists(newExePath))
                {
                    var files = Directory.GetFiles(tempDir, "*.exe", SearchOption.AllDirectories);
                    if (files.Length > 0)
                    {
                        newExePath = files[0];
                    }
                }

                var updaterPath = CreateUpdaterScript(tempDir, currentDir, exeName);
                
                var psi = new ProcessStartInfo
                {
                    FileName = updaterPath,
                    UseShellExecute = true,
                    WindowStyle = ProcessWindowStyle.Normal
                };
                
                using var updateProcess = Process.Start(psi);
                
                _logService.LogInfo("更新脚本已启动，程序即将关闭");
                System.Windows.Application.Current?.Dispatcher.InvokeAsync(() => System.Windows.Application.Current.Shutdown());
                
                return true;
            }
            catch (Exception ex)
            {
                if (tempDir != null && Directory.Exists(tempDir))
                {
                    try { Directory.Delete(tempDir, true); } catch (Exception innerEx)
                    { _logService?.LogWarning($"清理临时目录失败: {tempDir}, {innerEx.Message}"); }
                }
                _logService?.LogError($"安装更新失败: {ex.Message}");
                UpdateError?.Invoke(this, $"安装更新失败: {ex.Message}");
                return false;
            }
        }

        private string CreateUpdaterScript(string sourceDir, string targetDir, string exeName)
        {
            var scriptPath = Path.Combine(Path.GetTempPath(), AppConstants.Update.UpdateBatchFile);
            var currentProcessId = Environment.ProcessId;
            var oldBackup = OldVersionBackupName;

            var escapedSourceDir = FormatHelper.EscapeBatchArg(sourceDir);
            var escapedTargetDir = FormatHelper.EscapeBatchArg(targetDir);
            var escapedExeName = FormatHelper.EscapeBatchArg(exeName);
            
            var script = $@"@echo off
chcp 65001 >nul
title {_appConfigProvider.AppName} - 自动更新程序
echo ========================================
echo    {_appConfigProvider.AppName} - 自动更新程序
echo ========================================
echo.

:wait_process
tasklist /FI ""PID eq {currentProcessId}"" 2>nul | find ""{currentProcessId}"" >nul
if %errorlevel% equ 0 (
    timeout /t 1 /nobreak >nul
    goto wait_process
)

timeout /t 2 /nobreak >nul

echo [1/4] 备份旧版本...
if exist ""{escapedTargetDir}\{oldBackup}"" (
    echo 删除旧的备份文件...
    del /F /Q ""{escapedTargetDir}\{oldBackup}""
)

if exist ""{escapedTargetDir}\{escapedExeName}"" (
    echo 重命名当前版本为备份...
    ren ""{escapedTargetDir}\{escapedExeName}"" ""{oldBackup}""
)

echo [2/4] 安装新版本程序...
if exist ""{escapedSourceDir}\{escapedExeName}"" (
    copy /Y ""{escapedSourceDir}\{escapedExeName}"" ""{escapedTargetDir}\{escapedExeName}""
    echo 新版本程序已复制。
) else (
    echo 错误: 找不到新版本文件！
    echo 正在恢复旧版本...
    if exist ""{escapedTargetDir}\{oldBackup}"" (
        ren ""{escapedTargetDir}\{oldBackup}"" ""{escapedExeName}""
    )
    pause
    exit /b 1
)

echo [3/4] 更新数据文件...
if exist ""{escapedSourceDir}\Data"" (
    echo 正在增量更新Data目录...
    xcopy ""{escapedSourceDir}\Data"" ""{escapedTargetDir}\Data"" /E /Y /I /R
    echo Data目录更新完成。
) else (
    echo 更新包中没有Data目录，跳过。
)

echo [4/4] 清理临时文件...
rd /s /q ""{escapedSourceDir}"" 2>nul

echo.
echo ========================================
echo    更新完成！正在启动新版本...
echo ========================================
echo.

start """" ""{escapedTargetDir}\{escapedExeName}""

del ""%~f0""
exit
";

            File.WriteAllText(scriptPath, script);
            return scriptPath;
        }

        public void OpenReleasePage()
        {
            var url = !string.IsNullOrEmpty(UpdateInfoUrl) 
                ? _updateInfoUrl
                : string.Format(_releaseUrlTemplate, _giteeRepo);
            
            Process.Start(new ProcessStartInfo
            {
                FileName = url,
                UseShellExecute = true
            });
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
