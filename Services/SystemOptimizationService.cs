using System;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Win32;
using SmartDeployTool.Constants;
using SmartDeployTool.Helpers;

namespace SmartDeployTool.Services
{
    public interface ISystemOptimizationService
    {
        Task CleanTempFilesAsync(CancellationToken ct = default);
        Task ResetHostsFileAsync(CancellationToken ct = default);
        Task SetPowerPlanAsync(string powerPlan, CancellationToken ct = default);
        Task<string> GetCurrentPowerPlanAsync(CancellationToken ct = default);
        Task CleanWindowsUpdateCacheAsync(CancellationToken ct = default);
        Task FlushDnsAsync(CancellationToken ct = default);
        Task CleanThumbnailCacheAsync(CancellationToken ct = default);
        Task CleanMemoryAsync(CancellationToken ct = default);
        Task RestartExplorerAsync(CancellationToken ct = default);
        Task DisableAutoUpdateAsync(CancellationToken ct = default);
        Task EnableAutoUpdateAsync(CancellationToken ct = default);
        Task<bool> IsAutoUpdateEnabledAsync(CancellationToken ct = default);
        Task EnableHibernateAsync(CancellationToken ct = default);
        Task DisableHibernateAsync(CancellationToken ct = default);
        Task<bool> IsHibernateEnabledAsync(CancellationToken ct = default);
        Task CleanUpdateResidueAsync(CancellationToken ct = default);
        Task ResetLspAsync(CancellationToken ct = default);
        Task EnableUacAsync(CancellationToken ct = default);
        Task DisableUacAsync(CancellationToken ct = default);
        Task<bool> IsUacEnabledAsync(CancellationToken ct = default);
        void ExecuteSelfCleanup();
        event Action? RequestApplicationShutdown;
    }

    [SupportedOSPlatform("windows")]
    public class SystemOptimizationService : ISystemOptimizationService
    {
        private readonly ILogService _logService;
        private readonly IAppConfigProvider _appConfigProvider;

        [DllImport("psapi.dll")]
        private static extern bool EmptyWorkingSet(IntPtr hProcess);

        public SystemOptimizationService(ILogService logService, IAppConfigProvider appConfigProvider)
        {
            _logService = logService;
            _appConfigProvider = appConfigProvider;
        }

        public async Task CleanTempFilesAsync(CancellationToken ct = default)
        {
            await Task.Run(() =>
            {
                try
                {
                    var tempPath = Path.GetTempPath();
                    if (Directory.Exists(tempPath))
                    {
                        DeleteDirectoryContents(tempPath, ct);
                    }

                    ct.ThrowIfCancellationRequested();

                    var windowsTemp = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "Temp");
                    if (Directory.Exists(windowsTemp))
                    {
                        DeleteDirectoryContents(windowsTemp, ct);
                    }
                }
                catch (OperationCanceledException) { throw; }
                catch (Exception ex)
                {
                    _logService.LogWarning($"清理临时文件失败: {ex.Message}");
                }
            }, ct).ConfigureAwait(false);
        }

        private void DeleteDirectoryContents(string path, CancellationToken ct = default)
        {
            try
            {
                foreach (var file in Directory.GetFiles(path, "*", SearchOption.TopDirectoryOnly))
                {
                    ct.ThrowIfCancellationRequested();
                    TryDeleteFile(file);
                }

                foreach (var dir in Directory.GetDirectories(path))
                {
                    ct.ThrowIfCancellationRequested();
                    try
                    {
                        Directory.Delete(dir, true);
                    }
                    catch (Exception ex)
                    {
                        _logService.LogInfo($"删除子目录失败（可能被占用）: {dir} - {ex.Message}");
                    }
                }
            }
            catch (Exception ex)
            {
                _logService.LogWarning($"清理目录内容失败: {path} - {ex.Message}");
            }
        }

        private void TryDeleteFile(string file)
        {
            try
            {
                File.Delete(file);
            }
            catch (Exception ex)
            {
                _logService.LogInfo($"删除文件失败（可能被占用）: {file} - {ex.Message}");
            }
        }

        public async Task ResetHostsFileAsync(CancellationToken ct = default)
        {
            try
            {
                var hostsPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "System32", "drivers", "etc", "hosts");
                var defaultHostsContent = @"# Copyright (c) 1993-2009 Microsoft Corp.
#
# This is a sample HOSTS file used by Microsoft TCP/IP for Windows.
#
# This file contains the mappings of IP addresses to host names. Each
# entry should be kept on an individual line. The IP address should
# be placed in the first column followed by the corresponding host name.
# The IP address and the host name should be separated by at least one
# space.
#
# Additionally, comments (such as these) may be inserted on individual
# lines or following the machine name denoted by a '#' symbol.
#
# For example:
#
#      102.54.94.97     rhino.acme.com          # source server
#       38.25.63.10     x.acme.com              # x client host

# localhost name resolution is handled within DNS itself.
#	127.0.0.1       localhost
#	::1             localhost
";
                await Task.Run(() => File.WriteAllText(hostsPath, defaultHostsContent, Encoding.UTF8), ct).ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                _logService.LogWarning($"重置HOSTS文件失败: {ex.Message}");
            }
        }

        public async Task SetPowerPlanAsync(string powerPlan, CancellationToken ct = default)
        {
            try
            {
                var guid = powerPlan.ToLower() switch
                {
                    "ultimate performance" => AppConstants.PowerPlan.UltimatePerformance,
                    "high performance" => AppConstants.PowerPlan.HighPerformance,
                    "power saver" => AppConstants.PowerPlan.PowerSaver,
                    _ => AppConstants.PowerPlan.Balanced
                };

                await RunProcessAsync("powercfg", $"/setactive {guid}", ct: ct).ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                _logService.LogWarning($"设置电源计划失败: {ex.Message}");
            }
        }

        public async Task<string> GetCurrentPowerPlanAsync(CancellationToken ct = default)
        {
            try
            {
                var output = await RunProcessWithOutputAsync("powercfg", "/getactivescheme", ct).ConfigureAwait(false);

                if (output.Contains(AppConstants.PowerPlan.UltimatePerformance, StringComparison.OrdinalIgnoreCase))
                    return "Ultimate Performance";

                if (output.Contains(AppConstants.PowerPlan.HighPerformance, StringComparison.OrdinalIgnoreCase))
                    return "High Performance";

                if (output.Contains(AppConstants.PowerPlan.PowerSaver, StringComparison.OrdinalIgnoreCase))
                    return "Power Saver";

                return "Balanced";
            }
            catch (Exception ex)
            {
                _logService.LogWarning($"获取电源计划失败: {ex.Message}");
                return "Balanced";
            }
        }

        public async Task CleanWindowsUpdateCacheAsync(CancellationToken ct = default)
        {
            try
            {
                await RunProcessAsync("cmd.exe", "/c net stop bits && net stop wuauserv", runAs: true, ct: ct).ConfigureAwait(false);
                await Task.Delay(1000, ct).ConfigureAwait(false);

                var softwareDistribution = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "SoftwareDistribution", "Download");
                if (Directory.Exists(softwareDistribution))
                {
                    await Task.Run(() => DeleteDirectoryContents(softwareDistribution, ct), ct).ConfigureAwait(false);
                }

                await RunProcessAsync("cmd.exe", "/c net start wuauserv && net start bits", runAs: true, ct: ct).ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                _logService.LogWarning($"清理Windows更新缓存失败: {ex.Message}");
            }
        }

        public async Task FlushDnsAsync(CancellationToken ct = default)
        {
            try
            {
                await RunProcessAsync("ipconfig", "/flushdns", ct: ct).ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                _logService.LogWarning($"刷新DNS失败: {ex.Message}");
            }
        }

        public async Task CleanThumbnailCacheAsync(CancellationToken ct = default)
        {
            try
            {
                var thumbCachePath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Microsoft", "Windows", "Explorer");
                if (Directory.Exists(thumbCachePath))
                {
                    await Task.Run(() =>
                    {
                        foreach (var file in Directory.GetFiles(thumbCachePath, "thumbcache_*.db"))
                        {
                            ct.ThrowIfCancellationRequested();
                            TryDeleteFile(file);
                        }
                    }, ct).ConfigureAwait(false);
                }
            }
            catch (Exception ex)
            {
                _logService.LogWarning($"清理缩略图缓存失败: {ex.Message}");
            }
        }

        public async Task CleanMemoryAsync(CancellationToken ct = default)
        {
            try
            {
                await Task.Run(() =>
                {
                    using var currentProcess = Process.GetCurrentProcess();
                    try
                    {
                        EmptyWorkingSet(currentProcess.Handle);
                    }
                    catch (Exception ex)
                    {
                        _logService.LogInfo($"清理当前进程内存失败: {ex.Message}");
                    }
                }).ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                _logService.LogWarning($"内存清理失败: {ex.Message}");
            }
        }

        public async Task RestartExplorerAsync(CancellationToken ct = default)
        {
            try
            {
                await RunProcessAsync("taskkill", "/f /im explorer.exe", ct: ct).ConfigureAwait(false);
                await Task.Delay(500, ct).ConfigureAwait(false);

                var process = Process.Start(new ProcessStartInfo
                {
                    FileName = "explorer.exe",
                    UseShellExecute = true
                });
                if (process == null)
                {
                    _logService.LogWarning("启动资源管理器失败: Process.Start 返回 null");
                }
                else
                {
                    process.Dispose();
                }
            }
            catch (Exception ex)
            {
                _logService.LogWarning($"重启资源管理器失败: {ex.Message}");
            }
        }

        public async Task DisableAutoUpdateAsync(CancellationToken ct = default)
        {
            try
            {
                await RunProcessAsync("reg.exe",
                    "add \"HKLM\\SOFTWARE\\Policies\\Microsoft\\Windows\\WindowsUpdate\\AU\" /v NoAutoUpdate /t REG_DWORD /d 1 /f",
                    runAs: true, ct: ct).ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                _logService.LogWarning($"禁用自动更新失败: {ex.Message}");
            }
        }

        public async Task EnableAutoUpdateAsync(CancellationToken ct = default)
        {
            try
            {
                await RunProcessAsync("reg.exe",
                    "add \"HKLM\\SOFTWARE\\Policies\\Microsoft\\Windows\\WindowsUpdate\\AU\" /v NoAutoUpdate /t REG_DWORD /d 0 /f",
                    runAs: true, ct: ct).ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                _logService.LogWarning($"启用自动更新失败: {ex.Message}");
            }
        }

        public async Task<bool> IsAutoUpdateEnabledAsync(CancellationToken ct = default)
        {
            return await Task.Run(() =>
            {
                try
                {
                    var value = Registry.GetValue(
                        @"HKEY_LOCAL_MACHINE\SOFTWARE\Policies\Microsoft\Windows\WindowsUpdate\AU",
                        "NoAutoUpdate", null);

                    if (value is int intValue)
                    {
                        return intValue != 1;
                    }

                    return true;
                }
                catch (Exception ex)
                {
                    _logService.LogInfo($"查询自动更新状态失败: {ex.Message}");
                    return true;
                }
            }).ConfigureAwait(false);
        }

        public async Task EnableHibernateAsync(CancellationToken ct = default)
        {
            try
            {
                await RunProcessAsync("powercfg", "/hibernate on", runAs: true, ct: ct).ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                _logService.LogWarning($"启用休眠失败: {ex.Message}");
            }
        }

        public async Task DisableHibernateAsync(CancellationToken ct = default)
        {
            try
            {
                await RunProcessAsync("powercfg", "/hibernate off", runAs: true, ct: ct).ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                _logService.LogWarning($"禁用休眠失败: {ex.Message}");
            }
        }

        public async Task<bool> IsHibernateEnabledAsync(CancellationToken ct = default)
        {
            try
            {
                var output = await RunProcessWithOutputAsync("powercfg", "/a", ct).ConfigureAwait(false);

                return output.Contains("休眠已启用", StringComparison.OrdinalIgnoreCase) ||
                       (!output.Contains("Hibernation has not been enabled", StringComparison.OrdinalIgnoreCase) &&
                        output.Contains("The hiberfile size", StringComparison.OrdinalIgnoreCase));
            }
            catch (Exception ex)
            {
                _logService.LogInfo($"查询休眠状态失败: {ex.Message}");
                return false;
            }
        }

        public async Task CleanUpdateResidueAsync(CancellationToken ct = default)
        {
            try
            {
                var paths = new[]
                {
                    Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "SoftwareDistribution", "Download"),
                    Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "WinSxS", "Backup"),
                    Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "Temp")
                };

                await RunProcessAsync("cmd.exe", "/c net stop bits && net stop wuauserv", runAs: true, ct: ct).ConfigureAwait(false);
                await Task.Delay(1000, ct).ConfigureAwait(false);

                foreach (var path in paths)
                {
                    ct.ThrowIfCancellationRequested();
                    if (Directory.Exists(path))
                    {
                        try
                        {
                            await Task.Run(() => DeleteDirectoryContents(path, ct), ct).ConfigureAwait(false);
                        }
                        catch (Exception ex)
                        {
                            _logService.LogInfo($"清理更新残留失败: {path} - {ex.Message}");
                        }
                    }
                }

                await RunProcessAsync("cmd.exe", "/c net start wuauserv && net start bits", runAs: true, ct: ct).ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                _logService.LogWarning($"清理更新残留失败: {ex.Message}");
            }
        }

        public async Task ResetLspAsync(CancellationToken ct = default)
        {
            try
            {
                await RunProcessAsync("netsh", "winsock reset", runAs: true, ct: ct).ConfigureAwait(false);
                await RunProcessAsync("netsh", "int ip reset", runAs: true, ct: ct).ConfigureAwait(false);
                await RunProcessAsync("ipconfig", "/flushdns", ct: ct).ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                _logService.LogWarning($"重置LSP失败: {ex.Message}");
            }
        }

        public async Task EnableUacAsync(CancellationToken ct = default)
        {
            try
            {
                await RunProcessAsync("reg.exe",
                    "add \"HKLM\\SOFTWARE\\Microsoft\\Windows\\CurrentVersion\\Policies\\System\" /v EnableLUA /t REG_DWORD /d 1 /f",
                    runAs: true, ct: ct).ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                _logService.LogWarning($"启用UAC失败: {ex.Message}");
            }
        }

        public async Task DisableUacAsync(CancellationToken ct = default)
        {
            try
            {
                await RunProcessAsync("reg.exe",
                    "add \"HKLM\\SOFTWARE\\Microsoft\\Windows\\CurrentVersion\\Policies\\System\" /v EnableLUA /t REG_DWORD /d 0 /f",
                    runAs: true, ct: ct).ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                _logService.LogWarning($"禁用UAC失败: {ex.Message}");
            }
        }

        public async Task<bool> IsUacEnabledAsync(CancellationToken ct = default)
        {
            return await Task.Run(() =>
            {
                try
                {
                    var value = Registry.GetValue(
                        @"HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\Windows\CurrentVersion\Policies\System",
                        "EnableLUA", null);

                    if (value is int intValue)
                    {
                        return intValue == 1;
                    }

                    return true;
                }
                catch (Exception ex)
                {
                    _logService.LogInfo($"查询UAC状态失败: {ex.Message}");
                    return true;
                }
            }).ConfigureAwait(false);
        }

        private static Task RunProcessAsync(string fileName, string arguments, bool runAs = false, CancellationToken ct = default)
        {
            return ProcessHelper.RunAsync(fileName, arguments, runAs, ct);
        }

        private static async Task<string> RunProcessWithOutputAsync(string fileName, string arguments, CancellationToken ct = default)
        {
            var (output, _) = await ProcessHelper.RunWithOutputAsync(fileName, arguments, ct);
            return output;
        }

        public void ExecuteSelfCleanup()
        {
            try
            {
                var currentExePath = Environment.ProcessPath ?? throw new InvalidOperationException("无法确定当前程序路径");
                var programDir = Path.GetDirectoryName(currentExePath) ?? AppContext.BaseDirectory;
                var exeName = Path.GetFileName(currentExePath);

                var escapedProgramDir = FormatHelper.EscapeBatchArg(programDir);
                var escapedExeName = FormatHelper.EscapeBatchArg(exeName);

                var cleanupScript = Path.Combine(Path.GetTempPath(), "cleanup_deploytool.bat");
                var scriptContent = $@"@echo off
chcp 65001 >nul
title {_appConfigProvider.AppName} - 清理程序
echo ========================================
echo    {_appConfigProvider.AppName} - 自动清理程序
echo ========================================
echo.
echo [信息] 正在等待程序退出...

:wait_process
tasklist /FI ""PID eq {Environment.ProcessId}"" 2>nul | find ""{Environment.ProcessId}"" >nul
if %errorlevel% equ 0 (
    timeout /t 1 /nobreak >nul
    goto wait_process
)

echo [信息] 程序已退出，开始清理...
echo.

rd /s /q ""{escapedProgramDir}"" 2>nul

if exist ""{escapedProgramDir}"" (
    echo [警告] 部分文件可能仍在使用，等待后重试...
    timeout /t 2 /nobreak >nul
    rd /s /q ""{escapedProgramDir}"" 2>nul
)

if exist ""{escapedProgramDir}"" (
    echo [失败] 无法完全删除文件夹
    echo [路径] {escapedProgramDir}
) else (
    echo [成功] 清理完成！
)

echo.
echo ========================================
echo 按任意键关闭此窗口...
pause >nul
";

                File.WriteAllText(cleanupScript, scriptContent);

                var psi = new ProcessStartInfo
                {
                    FileName = cleanupScript,
                    UseShellExecute = true,
                    WindowStyle = ProcessWindowStyle.Normal
                };
                using (Process.Start(psi)) { }

                RequestApplicationShutdown?.Invoke();
            }
            catch (Exception ex)
            {
                Controls.CustomDialogWindow.ShowError($"清理失败: {ex.Message}", "错误");
            }
        }

        public event Action? RequestApplicationShutdown;
    }
}
