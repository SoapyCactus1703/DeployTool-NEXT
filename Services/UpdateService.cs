using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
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
        Task<bool> DownloadUpdateAsync(string downloadUrl, string savePath, CancellationToken cancellationToken = default);
        bool InstallUpdate(string zipPath);
        void OpenReleasePage();
        bool HasOldBackup();
        void DeleteOldBackup();
    }

    public class UpdateService : IUpdateService, IDisposable
    {
        private readonly HttpClient _httpClient;
        private readonly ILogService _logService;
        private readonly string _giteeRepo;
        private const string ApiBaseUrl = "https://gitee.com/api/v5";
        
        public string CurrentVersion { get; }
        public string OldVersionBackupName => "SmartDeployTool_旧版本.exe";
        public string UpdateInfoUrl { get; private set; } = "";
        
        public event EventHandler<DownloadProgressEventArgs>? DownloadProgressChanged;
        public event EventHandler<string>? UpdateError;

        public UpdateService(ILogService logService, IAppConfigProvider appConfigProvider)
        {
            _logService = logService;
            _giteeRepo = appConfigProvider.GiteeRepo;
            _httpClient = new HttpClient();
            _httpClient.DefaultRequestHeaders.Add("User-Agent", "SmartDeployTool-Updater");
            _httpClient.Timeout = TimeSpan.FromMinutes(10);
            
            CurrentVersion = AppVersion.Version;
        }

        public async Task<UpdateInfo?> CheckForUpdateAsync()
        {
            try
            {
                _logService.LogInfo($"正在检查更新，当前版本: v{CurrentVersion}");
                var url = $"{ApiBaseUrl}/repos/{_giteeRepo}/releases/latest";
                var response = await _httpClient.GetStringAsync(url);
                var release = JsonSerializer.Deserialize<GiteeRelease>(response);
                
                if (release == null || release.Assets == null)
                    return null;

                var latestVersion = release.TagName?.TrimStart('v') ?? "0.0.0";
                
                var updateInfo = new UpdateInfo
                {
                    Version = latestVersion,
                    ReleaseNotes = release.Body ?? "暂无更新说明",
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
                var latestParts = latest.Split('.').Select(int.Parse).ToArray();
                var currentParts = current.Split('.').Select(int.Parse).ToArray();
                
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

        public async Task<bool> DownloadUpdateAsync(string downloadUrl, string savePath, CancellationToken cancellationToken = default)
        {
            try
            {
                _logService.LogInfo($"开始下载更新: {downloadUrl}");
                
                var directory = Path.GetDirectoryName(savePath);
                if (!string.IsNullOrEmpty(directory) && !Directory.Exists(directory))
                {
                    Directory.CreateDirectory(directory);
                }

                using var response = await _httpClient.GetAsync(downloadUrl, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
                response.EnsureSuccessStatusCode();

                var totalBytes = response.Content.Headers.ContentLength ?? -1L;
                var canReportProgress = totalBytes != -1;

                using var contentStream = await response.Content.ReadAsStreamAsync(cancellationToken);
                using var fileStream = new FileStream(savePath, FileMode.Create, FileAccess.Write, FileShare.None, 8192, true);

                var buffer = new byte[8192];
                var totalBytesRead = 0L;
                int bytesRead;

                while ((bytesRead = await contentStream.ReadAsync(buffer, cancellationToken)) > 0)
                {
                    await fileStream.WriteAsync(buffer.AsMemory(0, bytesRead), cancellationToken);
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

        public bool InstallUpdate(string zipPath)
        {
            try
            {
                _logService.LogInfo("开始安装更新...");
                
                var currentExePath = Environment.ProcessPath ?? throw new InvalidOperationException("无法确定当前程序路径");
                var currentDir = Path.GetDirectoryName(currentExePath) ?? AppDomain.CurrentDomain.BaseDirectory;
                var exeName = Path.GetFileName(currentExePath);
                var currentExe = currentExePath;
                var oldBackup = Path.Combine(currentDir, OldVersionBackupName);
                
                var tempDir = Path.Combine(Path.GetTempPath(), $"SmartDeployTool_Update_{Guid.NewGuid():N}");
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
                
                using (Process.Start(psi)) { }
                
                _logService.LogInfo("更新脚本已启动，程序即将关闭");
                System.Windows.Application.Current?.Dispatcher.InvokeAsync(() => System.Windows.Application.Current.Shutdown());
                
                return true;
            }
            catch (Exception ex)
            {
                _logService.LogError($"安装更新失败: {ex.Message}");
                UpdateError?.Invoke(this, $"安装更新失败: {ex.Message}");
                return false;
            }
        }

        private string CreateUpdaterScript(string sourceDir, string targetDir, string exeName)
        {
            var scriptPath = Path.Combine(Path.GetTempPath(), "update_smart_deploy_tool.bat");
            var currentProcessId = Environment.ProcessId;
            var oldBackup = OldVersionBackupName;

            var escapedSourceDir = FormatHelper.EscapeBatchArg(sourceDir);
            var escapedTargetDir = FormatHelper.EscapeBatchArg(targetDir);
            var escapedExeName = FormatHelper.EscapeBatchArg(exeName);
            
            var script = $@"@echo off
chcp 65001 >nul
title 西林民高系统工具箱 - 自动更新程序
echo ========================================
echo    西林民高系统工具箱 - 自动更新程序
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
                ? UpdateInfoUrl 
                : $"https://gitee.com/{_giteeRepo}/releases";
            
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

        public void Dispose()
        {
            _httpClient.Dispose();
        }
    }
}
