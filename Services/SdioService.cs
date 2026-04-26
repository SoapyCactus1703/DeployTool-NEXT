using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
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

    public class SdioService : ISdioService
    {
        private readonly ILogService _logService;
        private readonly IAppConfigProvider _appConfigProvider;
        private string _sdioBasePath;
        private bool _isSdioAvailable;
        private readonly object _processLock = new();
        private readonly object _stateLock = new();
        private Process? _currentProcess;

        private static readonly string[] SkipHwidPrefixes =
        {
            "STORAGE\\Volume",
            "SWD\\",
            "HTREE\\",
            "ROOT\\",
            "ACPI\\PNP0C",
            "ACPI\\VEN_PNP&DEV_0C",
            "*PNP0C",
            "ACPI\\GenuineIntel",
            "*GenuineIntel",
            "ACPI\\Processor",
            "GenCdRom",
            "DISPLAY\\",
            "{1ed2bbf9-",
            "{71a27cdd-",
            "HID\\",
        };

        private static readonly string[] SkipNames =
        {
            "Motherboard resources",
            "ACPI Fan",
            "Volume",
            "Local Print Queue",
            "Microsoft Hyper-V",
            "System timer",
            "System CMOS",
            "Programmable interrupt controller",
            "High precision event timer",
            "Numeric data processor",
            "PCI standard host CPU bridge",
            "PCI standard ISA bridge",
            "Composite Bus Enumerator",
            "Microsoft Basic Display Adapter",
        };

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
                    Arguments = AppConstants.Drivers.Driver360Args,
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
                Arguments = AppConstants.Drivers.SdioScanArgs,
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

            var result = ParseLog(latestLog);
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
                Arguments = AppConstants.Drivers.SdioInstallArgs,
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
                Arguments = $"{AppConstants.Drivers.SdioSingleInstallArg} \"{hwid}\" \"{infFile}\"",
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
            var result = new SdioScanResult();

            try
            {
                var gbkEncoding = System.Text.Encoding.GetEncoding(AppConstants.Drivers.SdioEncoding);
                var lines = File.ReadAllLines(logPath, gbkEncoding);
                ParseDevicesFromLog(lines, result);
            }
            catch (Exception ex)
            {
                _logService.LogError($"解析SDIO日志失败: {ex.Message}");
            }

            return result;
        }

        internal void ParseDevicesFromLog(string[] lines, SdioScanResult result)
        {
            var managerDevices = ParseManagerSection(lines);
            var seenHwids = new HashSet<string>();
            var seenNames = new HashSet<string>();

            var i = 0;
            while (i < lines.Length)
            {
                if (lines[i].Trim() == AppConstants.SdioParsing.DeviceInfoMarker)
                {
                    var device = ParseDeviceInfo(lines, ref i);

                    if (device == null || string.IsNullOrEmpty(device.Name))
                        continue;

                    var nameKey = $"{device.Name}|{device.Manufacturer}";
                    if (!string.IsNullOrEmpty(device.HwidReg))
                    {
                        if (!seenHwids.Add(device.HwidReg))
                            continue;
                        seenNames.Add(nameKey);
                    }
                    else
                    {
                        if (!seenNames.Add(nameKey))
                            continue;
                    }

                    var managerMatch = managerDevices.FirstOrDefault(d =>
                        d.HwidReg == device.HwidReg ||
                        (d.Name == device.Name && d.Manufacturer == device.Manufacturer));

                    if (managerMatch != null)
                    {
                        device.MatchType = managerMatch.MatchType;
                        if (managerMatch.BetterDriver != null)
                        {
                            device.BetterDriver = managerMatch.BetterDriver;
                        }
                    }
                    else
                    {
                        device.MatchType = DriverMatchType.CurrentIsBest;
                    }

                    if (IsSignificantDevice(device))
                    {
                        result.Devices.Add(device);
                    }
                }
                else
                {
                    i++;
                }
            }

            var sorted = result.Devices.OrderBy(d => d.MatchType == DriverMatchType.NotInstalled ? 0
                : d.MatchType == DriverMatchType.BetterMatch ? 1 : 2)
                .ThenBy(d => d.Name)
                .ToList();
            result.Devices.Clear();
            foreach (var d in sorted)
                result.Devices.Add(d);
        }

        private List<SdioDeviceInfo> ParseManagerSection(string[] lines)
        {
            var devices = new List<SdioDeviceInfo>();

            for (var i = 0; i < lines.Length; i++)
            {
                if (lines[i].Trim() == AppConstants.SdioParsing.ManagerPrintStart)
                {
                    i++;
                    while (i < lines.Length && !lines[i].Trim().StartsWith(AppConstants.SdioParsing.ManagerPrintEnd))
                    {
                        if (lines[i].Trim() == AppConstants.SdioParsing.DeviceInfoMarker)
                        {
                            var device = ParseDeviceInfo(lines, ref i);
                            if (device != null)
                            {
                                device.MatchType = DriverMatchType.NotInstalled;

                                while (i < lines.Length)
                                {
                                    var line = lines[i].Trim();
                                    if (line == AppConstants.SdioParsing.DeviceInfoMarker || line.StartsWith(AppConstants.SdioParsing.ManagerPrintEnd))
                                        break;

                                    if (line.StartsWith("$"))
                                    {
                                        i++;
                                        continue;
                                    }

                                    if (line.Contains("|") && !line.StartsWith("altsectscore"))
                                    {
                                        var betterDriver = ParseMatcherLine(line);
                                        if (betterDriver != null)
                                        {
                                            device.BetterDriver = betterDriver;
                                            device.MatchType = DriverMatchType.BetterMatch;
                                        }
                                        i++;
                                        continue;
                                    }

                                    i++;
                                }

                                devices.Add(device);
                            }
                        }
                        else
                        {
                            i++;
                        }
                    }
                    break;
                }
            }

            return devices;
        }

        private SdioDeviceInfo? ParseDeviceInfo(string[] lines, ref int i)
        {
            var device = new SdioDeviceInfo();
            i++;

            while (i < lines.Length)
            {
                var line = lines[i];

                if (line.Trim() == AppConstants.SdioParsing.DeviceInfoMarker || line.Trim() == AppConstants.SdioParsing.DriverInfoMarker || line.Trim() == AppConstants.SdioParsing.HardwareIdMarker || line.Trim() == AppConstants.SdioParsing.CompatibleIdMarker)
                    break;

                var trimmed = line.TrimStart();
                if (trimmed.StartsWith("Name:"))
                    device.Name = trimmed.Substring(5).Trim();
                else if (trimmed.StartsWith("Status:"))
                {
                    device.Status = trimmed.Substring(7).Trim();
                    device.DeviceStatus = ParseDeviceStatus(device.Status);
                }
                else if (trimmed.StartsWith("Manufacturer:"))
                    device.Manufacturer = trimmed.Substring(13).Trim();
                else if (trimmed.StartsWith("HWID_reg"))
                    device.HwidReg = trimmed.Substring(8).Trim();
                else if (trimmed.StartsWith("Class:"))
                    device.Class = trimmed.Substring(6).Trim();
                else if (trimmed.StartsWith("ConfigFlags:"))
                    device.ConfigFlags = trimmed.Substring(11).Trim();

                i++;
            }

            if (i < lines.Length && lines[i].Trim() == AppConstants.SdioParsing.DriverInfoMarker)
            {
                device.CurrentDriver = ParseDriverInfo(lines, ref i);
            }

            while (i < lines.Length)
            {
                var line = lines[i].Trim();
                if (line == AppConstants.SdioParsing.DeviceInfoMarker || line.StartsWith("{") || line.StartsWith("}"))
                {
                    if (line == AppConstants.SdioParsing.DeviceInfoMarker || line.StartsWith("{") || line.StartsWith("}"))
                        break;
                }
                i++;
            }

            return string.IsNullOrEmpty(device.Name) ? null : device;
        }

        private SdioDriverInfo ParseDriverInfo(string[] lines, ref int i)
        {
            var driver = new SdioDriverInfo();
            i++;

            while (i < lines.Length)
            {
                var line = lines[i];
                var trimmed = line.TrimStart();

                if (trimmed == AppConstants.SdioParsing.HardwareIdMarker || trimmed == AppConstants.SdioParsing.DeviceInfoMarker || trimmed == AppConstants.SdioParsing.DriverInfoMarker || trimmed == AppConstants.SdioParsing.CompatibleIdMarker)
                    break;

                if (trimmed.StartsWith("Name:"))
                    driver.Name = trimmed.Substring(5).Trim();
                else if (trimmed.StartsWith("Provider:"))
                    driver.Provider = trimmed.Substring(9).Trim();
                else if (trimmed.StartsWith("Date:"))
                    driver.Date = trimmed.Substring(5).Trim();
                else if (trimmed.StartsWith("Version:"))
                    driver.Version = trimmed.Substring(8).Trim();
                else if (trimmed.StartsWith("HWID:"))
                    driver.Hwid = trimmed.Substring(5).Trim();
                else if (trimmed.StartsWith("inf:"))
                    driver.Inf = trimmed.Substring(4).Trim();
                else if (trimmed.StartsWith("Score:"))
                    driver.Score = trimmed.Substring(6).Trim();
                else if (trimmed.StartsWith("Signat:"))
                    driver.Signat = trimmed.Substring(7).Trim();

                i++;
            }

            return driver;
        }

        private SdioDriverInfo? ParseMatcherLine(string line)
        {
            var parts = line.Split('|');
            if (parts.Length < 14) return null;

            try
            {
                return new SdioDriverInfo
                {
                    Score = parts[1].Trim(),
                    Date = parts[2].Trim(),
                    DrvSection = parts[6].Trim(),
                    PackName = parts[7].Trim(),
                    Inf = parts[9].Trim(),
                    Provider = parts[10].Trim(),
                    Version = parts[11].Trim(),
                    Hwid = parts[12].Trim(),
                    Name = parts[13].Trim()
                };
            }
            catch (Exception ex)
            {
                _logService.LogInfo($"解析匹配行失败: {ex.Message}");
                return null;
            }
        }

        private bool IsSignificantDevice(SdioDeviceInfo device)
        {
            var hwid = device.CurrentDriver?.Hwid ?? device.HwidReg;
            foreach (var prefix in SkipHwidPrefixes)
            {
                if (hwid.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                    return false;
            }

            var name = device.CurrentDriver?.Name ?? device.Name;
            foreach (var skip in SkipNames)
            {
                if (name.Contains(skip, StringComparison.OrdinalIgnoreCase))
                    return false;
            }

            return true;
        }

        private DriverDeviceStatus ParseDeviceStatus(string status)
        {
            if (status.Contains("running", StringComparison.OrdinalIgnoreCase))
                return DriverDeviceStatus.Running;
            if (status.Contains("Not Installed", StringComparison.OrdinalIgnoreCase) ||
                status.Contains("No driver", StringComparison.OrdinalIgnoreCase))
                return DriverDeviceStatus.NotInstalled;
            if (status.Contains("problem", StringComparison.OrdinalIgnoreCase))
                return DriverDeviceStatus.Problem;
            if (status.Contains("stopped", StringComparison.OrdinalIgnoreCase))
                return DriverDeviceStatus.Stopped;
            return DriverDeviceStatus.Unknown;
        }
    }
}
