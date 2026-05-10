using System;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Win32;
using SmartDeployTool.Constants;
using SmartDeployTool.Helpers;

namespace SmartDeployTool.Services
{
    [SupportedOSPlatform("windows")]
    public partial class SystemOptimizationService
    {
        public async Task FlushDnsAsync(CancellationToken ct = default)
        {
            await _logService.SafeExecuteAsync(async () =>
            {
                await RunProcessAsync("ipconfig", "/flushdns", ct: ct).ConfigureAwait(false);
            }, "刷新DNS", ct).ConfigureAwait(false);
        }

        public async Task RestartExplorerAsync(CancellationToken ct = default)
        {
            await _logService.SafeExecuteAsync(async () =>
            {
                await RunProcessAsync("taskkill", "/f /im explorer.exe", ct: ct).ConfigureAwait(false);
                await Task.Delay(500, ct).ConfigureAwait(false);
                ProcessHelper.StartShellProcess("explorer.exe");
            }, "重启资源管理器", ct).ConfigureAwait(false);
        }

        public async Task SetAutoUpdateAsync(bool enabled, CancellationToken ct = default)
        {
            var opName = enabled ? "启用自动更新" : "禁用自动更新";
            await _logService.SafeExecuteAsync(async () =>
            {
                var value = enabled ? "0" : "1";
                await RunProcessAsync("reg.exe",
                    $"add \"HKLM\\SOFTWARE\\Policies\\Microsoft\\Windows\\WindowsUpdate\\AU\" /v NoAutoUpdate /t REG_DWORD /d {value} /f",
                    runAs: true, ct: ct).ConfigureAwait(false);
            }, opName, ct).ConfigureAwait(false);
        }

        public async Task<bool> IsAutoUpdateEnabledAsync(CancellationToken ct = default)
        {
            return await _logService.SafeExecuteAsync(async () =>
            {
                return await Task.Run(() =>
                {
                    var value = Registry.GetValue(
                        @"HKEY_LOCAL_MACHINE\SOFTWARE\Policies\Microsoft\Windows\WindowsUpdate\AU",
                        "NoAutoUpdate", null);

                    if (value is int intValue)
                    {
                        return intValue != 1;
                    }

                    return true;
                }).ConfigureAwait(false);
            }, "查询自动更新状态", true, ct).ConfigureAwait(false) || true;
        }

        public async Task ResetLspAsync(CancellationToken ct = default)
        {
            await _logService.SafeExecuteAsync(async () =>
            {
                await RunProcessAsync("netsh", "winsock reset", runAs: true, ct: ct).ConfigureAwait(false);
                await RunProcessAsync("netsh", "int ip reset", runAs: true, ct: ct).ConfigureAwait(false);
                await RunProcessAsync("ipconfig", "/flushdns", ct: ct).ConfigureAwait(false);
            }, "重置LSP", ct).ConfigureAwait(false);
        }

        public async Task SetUacAsync(bool enabled, CancellationToken ct = default)
        {
            var opName = enabled ? "启用UAC" : "禁用UAC";
            await _logService.SafeExecuteAsync(async () =>
            {
                var value = enabled ? "1" : "0";
                await RunProcessAsync("reg.exe",
                    $"add \"HKLM\\SOFTWARE\\Microsoft\\Windows\\CurrentVersion\\Policies\\System\" /v EnableLUA /t REG_DWORD /d {value} /f",
                    runAs: true, ct: ct).ConfigureAwait(false);
            }, opName, ct).ConfigureAwait(false);
        }

        public async Task<bool> IsUacEnabledAsync(CancellationToken ct = default)
        {
            return await _logService.SafeExecuteAsync(async () =>
            {
                return await Task.Run(() =>
                {
                    var value = Registry.GetValue(
                        @"HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\Windows\CurrentVersion\Policies\System",
                        "EnableLUA", null);

                    if (value is int intValue)
                    {
                        return intValue == 1;
                    }

                    return true;
                }).ConfigureAwait(false);
            }, "查询UAC状态", true, ct).ConfigureAwait(false) || true;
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
    }
}
