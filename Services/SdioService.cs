using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.Versioning;
using System.Threading;
using System.Threading.Tasks;
using SmartDeployTool.Constants;
using SmartDeployTool.Models;

namespace SmartDeployTool.Services
{
    public interface ISdioService
    {
        string SdioPath { get; }
        bool IsSdioAvailable { get; }
        bool Is360DriverAvailable { get; }
        void RefreshPath();
        Task<SdioScanResult> ScanAsync(CancellationToken ct = default);
        Task<bool> InstallAllAsync(CancellationToken ct = default);
        Task<bool> InstallDriverAsync(string hwid, string infFile, CancellationToken ct = default);
        bool Launch360DriverMaster();
        event EventHandler<string>? OutputReceived;
        event EventHandler<bool>? InstallCompleted;
        event EventHandler? PathRefreshed;
    }

    [SupportedOSPlatform("windows")]
    public class SdioService : ISdioService
    {
        private readonly ILogService _logService;
        private readonly IAppConfigProvider _appConfigProvider;
        private readonly SdioLogParser _logParser;
        private string _sdioBasePath;
        private bool _isSdioAvailable;
        private readonly object _processLock = new();
        private readonly object _stateLock = new();
        private Process? _currentProcess;

        public string SdioPath { get { lock (_stateLock) return _sdioBasePath; } }
        public bool IsSdioAvailable { get { lock (_stateLock) return _isSdioAvailable; } }
        public bool Is360DriverAvailable => File.Exists(Get360DriverPath());

        public event EventHandler<string>? OutputReceived;
        public event EventHandler<bool>? InstallCompleted;
        public event EventHandler? PathRefreshed;

        public SdioService(ILogService logService, IAppConfigProvider appConfigProvider)
        {
            _logService = logService;
            _appConfigProvider = appConfigProvider;
            _logParser = new SdioLogParser(logService, appConfigProvider);
            System.Text.Encoding.RegisterProvider(System.Text.CodePagesEncodingProvider.Instance);
            (_sdioBasePath, _isSdioAvailable) = DetectSdioPath();
            _logService.LogInfo($"SDIO路径: {_sdioBasePath} (可用: {_isSdioAvailable})");
        }

        public void RefreshPath()
        {
            lock (_stateLock)
            {
                (_sdioBasePath, _isSdioAvailable) = DetectSdioPath();
                _logService.LogInfo($"SDIO路径刷新: {_sdioBasePath} (可用: {_isSdioAvailable})");
            }
            PathRefreshed?.Invoke(this, EventArgs.Empty);
        }

        private string Get360DriverPath()
        {
            var appDir = AppDomain.CurrentDomain.BaseDirectory;
            return Path.Combine(appDir, AppConstants.Paths.DataDir, AppConstants.Paths.FilesDir, AppConstants.Paths.DriversDir, _appConfigProvider.Driver360Filename);
        }

        public bool Launch360DriverMaster()
        {
            var exePath = Get360DriverPath();
            if (!File.Exists(exePath))
            {
                _logService.LogError($"360驱动大师未找到: {exePath}");
                return false;
            }

            try
            {
                var startInfo = new ProcessStartInfo
                {
                    FileName = exePath,
                    Arguments = _appConfigProvider.Driver360Args,
                    UseShellExecute = false,
                    CreateNoWindow = true
                };
                using var process = Process.Start(startInfo);
                _logService.LogInfo($"已启动360驱动大师: {exePath} -q");
                return true;
            }
            catch (Exception ex)
            {
                _logService.LogError($"启动360驱动大师失败: {ex.Message}");
                return false;
            }
        }

        private (string path, bool available) DetectSdioPath()
        {
            var appDir = AppDomain.CurrentDomain.BaseDirectory;
            var localSdioPath = Path.Combine(appDir, AppConstants.Paths.DataDir, AppConstants.Paths.FilesDir, AppConstants.Paths.DriversDir, AppConstants.Paths.SdioClientDir);

            if (Directory.Exists(localSdioPath) && CheckSdioExecutable(localSdioPath))
            {
                return (localSdioPath, true);
            }

            var fallbackPaths = new[]
            {
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86), AppConstants.Paths.SdioClientDir),
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), AppConstants.Paths.SdioClientDir)
            };

            foreach (var path in fallbackPaths)
            {
                if (Directory.Exists(path) && CheckSdioExecutable(path))
                {
                    return (path, true);
                }
            }

            return (localSdioPath, false);
        }

        private static bool CheckSdioExecutable(string path)
        {
            foreach (var exe in new[] { AppConstants.Drivers.SdioX64, AppConstants.Drivers.SdioX86 })
            {
                if (File.Exists(Path.Combine(path, exe))) return true;
            }
            if (Directory.GetFiles(path, AppConstants.Drivers.SdioX64SearchPattern).Length > 0) return true;
            if (Directory.GetFiles(path, AppConstants.Drivers.SdioSearchPattern).Length > 0) return true;
            return false;
        }

        public async Task<SdioScanResult> ScanAsync(CancellationToken ct = default)
        {
            string sdioBasePath;
            bool isSdioAvailable;
            lock (_stateLock) { sdioBasePath = _sdioBasePath; isSdioAvailable = _isSdioAvailable; }

            if (!isSdioAvailable)
            {
                _logService.LogError("SDIO不可用，无法扫描");
                return new SdioScanResult();
            }

            _logService.LogInfo("开始SDIO驱动扫描...");

            var exePath = GetSdioExePath();
            if (exePath == null)
            {
                _logService.LogError("未找到SDIO可执行文件");
                return new SdioScanResult();
            }

            var logsDir = Path.Combine(_sdioBasePath, AppConstants.Drivers.SdioLogsDir);
            Directory.CreateDirectory(logsDir);

            var beforeFiles = Directory.Exists(logsDir)
                ? Directory.GetFiles(logsDir, AppConstants.Drivers.SdioLogSearchPattern).ToList()
                : new List<string>();

            var startInfo = new ProcessStartInfo
            {
                FileName = exePath,
                Arguments = _appConfigProvider.SdioScanArgs,
                WorkingDirectory = _sdioBasePath,
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true
            };

            try
            {
                await RunProcessAsync(startInfo, ct).ConfigureAwait(false);
            }
            catch (OperationCanceledException)
            {
                _logService.LogWarning("SDIO扫描已取消");
                return new SdioScanResult();
            }
            catch (Exception ex)
            {
                _logService.LogError($"SDIO扫描失败: {ex.Message}");
                return new SdioScanResult();
            }

            await Task.Delay(1000, ct).ConfigureAwait(false);

            var afterFiles = Directory.Exists(logsDir)
                ? Directory.GetFiles(logsDir, AppConstants.Drivers.SdioLogSearchPattern).ToList()
                : new List<string>();

            var newFiles = afterFiles.Except(beforeFiles).ToList();
            if (newFiles.Count == 0 && afterFiles.Count > 0)
            {
                newFiles.Add(afterFiles.OrderByDescending(f => File.GetLastWriteTime(f)).First());
            }

            if (newFiles.Count == 0)
            {
                _logService.LogWarning("未找到SDIO日志文件");
                return new SdioScanResult();
            }

            var latestLog = newFiles.OrderByDescending(f => File.GetLastWriteTime(f)).First();
            _logService.LogInfo($"解析SDIO日志: {Path.GetFileName(latestLog)}");

            var result = _logParser.ParseLog(latestLog);
            _logService.LogInfo($"扫描完成: 共{result.TotalDevices}个设备, {result.NotInstalledCount}个未安装, {result.BetterMatchCount}个可更新");

            return result;
        }

        public async Task<bool> InstallAllAsync(CancellationToken ct = default)
        {
            string sdioBasePath;
            bool isSdioAvailable;
            lock (_stateLock) { sdioBasePath = _sdioBasePath; isSdioAvailable = _isSdioAvailable; }

            if (!isSdioAvailable)
            {
                _logService.LogError("SDIO不可用，无法安装");
                return false;
            }

            var exePath = GetSdioExePath();
            if (exePath == null) return false;

            _logService.LogInfo("开始SDIO自动安装所有驱动...");

            var startInfo = new ProcessStartInfo
            {
                FileName = exePath,
                Arguments = _appConfigProvider.SdioInstallArgs,
                WorkingDirectory = _sdioBasePath,
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true
            };

            try
            {
                var exitCode = await RunProcessAsync(startInfo, ct).ConfigureAwait(false);
                var success = exitCode == 0 || exitCode == 1;
                _logService.LogInfo($"SDIO自动安装完成, 退出码: {exitCode}");
                InstallCompleted?.Invoke(this, success);
                return success;
            }
            catch (OperationCanceledException)
            {
                _logService.LogWarning("SDIO安装已取消");
                return false;
            }
            catch (Exception ex)
            {
                _logService.LogError($"SDIO安装失败: {ex.Message}");
                InstallCompleted?.Invoke(this, false);
                return false;
            }
        }

        public async Task<bool> InstallDriverAsync(string hwid, string infFile, CancellationToken ct = default)
        {
            if (!IsSdioAvailable) return false;

            var exePath = GetSdioExePath();
            if (exePath == null) return false;

            _logService.LogInfo($"安装驱动: HWID={hwid}, INF={infFile}");

            var startInfo = new ProcessStartInfo
            {
                FileName = exePath,
                Arguments = $"{_appConfigProvider.SdioSingleInstallArg} \"{hwid}\" \"{infFile}\"",
                WorkingDirectory = _sdioBasePath,
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true
            };

            try
            {
                var exitCode = await RunProcessAsync(startInfo, ct).ConfigureAwait(false);
                var success = exitCode == 1 || exitCode == unchecked((int)0x80000001);
                _logService.LogInfo($"驱动安装完成, 退出码: {exitCode}, 成功: {success}");
                return success;
            }
            catch (Exception ex)
            {
                _logService.LogError($"驱动安装失败: {ex.Message}");
                return false;
            }
        }

        private string? GetSdioExePath()
        {
            foreach (var exe in _appConfigProvider.SdioExecutables)
            {
                var path = Path.Combine(_sdioBasePath, exe);
                if (File.Exists(path)) return path;
            }

            var anyExe = Directory.GetFiles(_sdioBasePath, AppConstants.Drivers.SdioX64SearchPattern)
                .Concat(Directory.GetFiles(_sdioBasePath, AppConstants.Drivers.SdioSearchPattern))
                .FirstOrDefault();

            return anyExe;
        }

        private async Task<int> RunProcessAsync(ProcessStartInfo startInfo, CancellationToken ct)
        {
            using var process = new Process { StartInfo = startInfo };
            lock (_processLock)
            {
                _currentProcess = process;
            }

            process.OutputDataReceived += (s, e) =>
            {
                if (e.Data != null)
                {
                    OutputReceived?.Invoke(this, e.Data);
                }
            };
            process.ErrorDataReceived += (s, e) =>
            {
                if (e.Data != null)
                {
                    OutputReceived?.Invoke(this, $"[ERR] {e.Data}");
                }
            };

            process.Start();
            process.BeginOutputReadLine();
            process.BeginErrorReadLine();

            ct.Register(() =>
            {
                try
                {
                    if (!process.HasExited)
                    {
                        process.Kill(entireProcessTree: true);
                    }
                }
                catch (Exception ex)
                {
                    _logService.LogInfo($"终止SDIO进程失败: {ex.Message}");
                }
            });

            try
            {
                await process.WaitForExitAsync(ct).ConfigureAwait(false);
                return process.ExitCode;
            }
            finally
            {
                lock (_processLock)
                {
                    _currentProcess = null;
                }
            }
        }

        internal SdioScanResult ParseLog(string logPath)
        {
            return _logParser.ParseLog(logPath);
        }

        internal void ParseDevicesFromLog(string[] lines, SdioScanResult result)
        {
            _logParser.ParseDevicesFromLog(lines, result);
        }
    }
}
