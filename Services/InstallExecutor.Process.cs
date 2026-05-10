using System;
using System.Diagnostics;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using SmartDeployTool.Constants;
using SmartDeployTool.Models;

namespace SmartDeployTool.Services
{
    public partial class InstallExecutor
    {
        private async Task<InstallResult> ExecuteProcessAsync(SoftwareInfo item, ProcessStartInfo startInfo, string successMessage, string failPrefix, CancellationToken ct)
        {
            var result = new InstallResult
            {
                SoftwareName = item.Name,
                FileName = item.File,
                StartTime = DateTime.Now,
                Status = InstallStatus.Running
            };

            try
            {
                using var process = new Process { StartInfo = startInfo };
                var outputBuilder = new StringBuilder();
                var errorBuilder = new StringBuilder();

                if (startInfo.RedirectStandardOutput)
                {
                    process.OutputDataReceived += (_, e) =>
                    {
                        if (e.Data != null) outputBuilder.AppendLine(e.Data);
                    };
                }
                if (startInfo.RedirectStandardError)
                {
                    process.ErrorDataReceived += (_, e) =>
                    {
                        if (e.Data != null) errorBuilder.AppendLine(e.Data);
                    };
                }

                process.Start();

                if (startInfo.RedirectStandardOutput) process.BeginOutputReadLine();
                if (startInfo.RedirectStandardError) process.BeginErrorReadLine();

                ct.Register(() =>
                {
                    try { if (!process.HasExited) process.Kill(); } catch { }
                });

                var timeout = TimeSpan.FromSeconds(item.TimeoutSeconds);
                var completed = await Task.Run(() => process.WaitForExit((int)timeout.TotalMilliseconds), ct).ConfigureAwait(false);

                if (startInfo.RedirectStandardOutput) process.WaitForExit();

                if (!completed)
                {
                    process.Kill();
                    result.Status = InstallStatus.Timeout;
                    result.Message = $"{failPrefix}超时";
                    result.ExitCode = -1;
                }
                else
                {
                    result.ExitCode = process.ExitCode;
                    result.Status = process.ExitCode == 0 || process.ExitCode == 3010
                        ? InstallStatus.Success
                        : InstallStatus.Failed;
                    result.Message = process.ExitCode == 0
                        ? successMessage
                        : process.ExitCode == 3010
                            ? $"{successMessage}，需要重启"
                            : $"{failPrefix}失败，退出码: {process.ExitCode}";
                }

                if (result.Status == InstallStatus.Failed)
                {
                    var errorOutput = errorBuilder.ToString().Trim();
                    var stdOutput = outputBuilder.ToString().Trim();
                    if (!string.IsNullOrEmpty(errorOutput))
                        result.Message += $" | {errorOutput}";
                    else if (!string.IsNullOrEmpty(stdOutput))
                        result.Message += $" | {stdOutput}";
                }
            }
            catch (OperationCanceledException)
            {
                result.Status = InstallStatus.Cancelled;
                result.Message = $"{failPrefix}已取消";
                result.ExitCode = -1;
            }
            catch (Exception ex)
            {
                result.Status = InstallStatus.Failed;
                result.Message = $"{failPrefix}异常: {ex.Message}";
                result.ExitCode = -1;
            }

            result.EndTime = DateTime.Now;
            return result;
        }

        private async Task<InstallResult> InstallWithRetryAsync(SoftwareInfo item, Func<SoftwareInfo, CancellationToken, Task<InstallResult>> installFunc, CancellationToken ct)
        {
            const int maxRetries = AppConstants.Install.MaxRetries;
            InstallResult result = await installFunc(item, ct).ConfigureAwait(false);

            if (result.Status == InstallStatus.Failed && maxRetries > 0)
            {
                for (int attempt = 1; attempt <= maxRetries; attempt++)
                {
                    if (ct.IsCancellationRequested) break;

                    Log($"↻ 重试 ({attempt}/{maxRetries}): {item.Name}");
                    await Task.Delay(AppConstants.Install.RetryDelayMs, ct).ConfigureAwait(false);
                    result = await installFunc(item, ct).ConfigureAwait(false);

                    if (result.Status != InstallStatus.Failed) break;
                }
            }

            return result;
        }

        private static InstallResult CreateFailedResult(SoftwareInfo item, string message)
        {
            return new InstallResult
            {
                SoftwareName = item.Name,
                FileName = item.File,
                StartTime = DateTime.Now,
                EndTime = DateTime.Now,
                Status = InstallStatus.Failed,
                Message = message,
                ExitCode = -1
            };
        }

        public void Dispose()
        {
            if (_disposed) return;
            lock (_ctsLock)
            {
                _cts?.Cancel();
                _cts?.Dispose();
                _cts = null;
            }
            _disposed = true;
        }
    }
}
