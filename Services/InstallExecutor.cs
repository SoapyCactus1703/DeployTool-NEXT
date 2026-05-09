using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.Versioning;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using SmartDeployTool.Constants;
using SmartDeployTool.Models;

namespace SmartDeployTool.Services
{
    public interface IInstallExecutor
    {
        event EventHandler<InstallProgress>? ProgressChanged;
        event EventHandler<InstallResult>? InstallCompleted;
        event EventHandler<string>? LogMessage;
        void Cancel();
        Task<DeploymentResult> ExecuteDeploymentAsync(DeploymentPlan plan, Dictionary<string, string> userSelections, CancellationToken cancellationToken = default);
    }

    [SupportedOSPlatform("windows")]
    public class InstallExecutor : IInstallExecutor, IDisposable
    {
        private readonly IDeploymentConfigService _configService;
        private readonly ILogService _logService;
        private readonly IAppConfigProvider _appConfigProvider;
        private CancellationTokenSource? _cts;
        private readonly object _ctsLock = new();
        private volatile bool _disposed;
        private volatile bool _isExecuting;

        public event EventHandler<InstallProgress>? ProgressChanged;
        public event EventHandler<InstallResult>? InstallCompleted;
        public event EventHandler<string>? LogMessage;

        public InstallExecutor(
            IDeploymentConfigService configService,
            ILogService logService,
            IAppConfigProvider appConfigProvider)
        {
            _configService = configService;
            _logService = logService;
            _appConfigProvider = appConfigProvider;
        }

        /// <summary>
        /// 获取数据目录路径
        /// </summary>
        private string DataPath => _configService.GetDataPath();

        public void Cancel()
        {
            lock (_ctsLock)
            {
                _cts?.Cancel();
            }
        }

        private void Log(string message)
        {
            _logService.LogInfo(message);
            LogMessage?.Invoke(this, message);
        }

        public async Task<DeploymentResult> ExecuteDeploymentAsync(
            DeploymentPlan plan,
            Dictionary<string, string> userSelections,
            CancellationToken cancellationToken = default)
        {
            lock (_ctsLock)
            {
                if (_isExecuting)
                    throw new InvalidOperationException("已有部署任务正在执行，请等待完成或取消后再试");

                var oldCts = _cts;
                _cts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
                oldCts?.Dispose();
                _isExecuting = true;
            }

            try
            {
                var result = new DeploymentResult
                {
                    PlanName = plan.Name,
                    StartTime = DateTime.Now
                };

                Log($"开始执行部署方案: {plan.Name}");

                var installList = BuildInstallList(plan, userSelections);
                var totalCount = installList.Count;
                var currentIndex = 0;

                Log($"共 {totalCount} 个安装任务");

                foreach (var item in installList)
                {
                    if (_cts.Token.IsCancellationRequested)
                    {
                        var remaining = installList.Count - currentIndex;
                        for (int i = currentIndex; i < installList.Count; i++)
                        {
                            Log($"○ 跳过: {installList[i].Name} (用户取消部署)");
                            result.Results.Add(new InstallResult
                            {
                                SoftwareName = installList[i].Name,
                                Status = InstallStatus.Cancelled,
                                Message = "用户取消部署，未执行"
                            });
                        }
                        if (remaining > 0)
                        {
                            Log($"已跳过剩余 {remaining} 个任务");
                        }
                        break;
                    }

                    currentIndex++;
                    var progress = new InstallProgress
                    {
                        CurrentSoftware = item.Name,
                        CurrentIndex = currentIndex,
                        TotalCount = totalCount,
                        CurrentStatus = InstallStatus.Running,
                        StatusMessage = GetStatusMessage(item)
                    };

                    ProgressChanged?.Invoke(this, progress);

                    InstallResult installResult;

                    try
                    {
                        installResult = item.InstallerType switch
                        {
                            "appx" => await InstallWithRetryAsync(item, InstallMsAppAsync, _cts.Token).ConfigureAwait(false),
                            "batch" => await ExecuteBatchScriptAsync(item, _cts.Token).ConfigureAwait(false),
                            "migrate_users" => await MigrateUsersAsync(item, _cts.Token).ConfigureAwait(false),
                            "open_txt" => await OpenTextFileAsync(item, _cts.Token).ConfigureAwait(false),
                            "inf_driver" => await InstallInfDriverAsync(item, _cts.Token).ConfigureAwait(false),
                            _ => await InstallWithRetryAsync(item, InstallSoftwareAsync, _cts.Token).ConfigureAwait(false)
                        };
                    }
                    catch (Exception ex)
                    {
                        installResult = new InstallResult
                        {
                            SoftwareName = item.Name,
                            FileName = item.File,
                            Status = InstallStatus.Failed,
                            Message = ex.Message,
                            ExitCode = -1
                        };
                    }

                    result.Results.Add(installResult);
                    InstallCompleted?.Invoke(this, installResult);

                    var statusIcon = installResult.IsSuccess ? "✓" : "✗";
                    Log($"{statusIcon} [{currentIndex}/{totalCount}] {item.Name}: {installResult.Message}");
                }

                result.EndTime = DateTime.Now;
                Log($"部署完成，成功: {result.SuccessCount}，失败: {result.FailedCount}，跳过: {result.SkippedCount}");

                return result;
            }
            finally
            {
                lock (_ctsLock)
                {
                    _isExecuting = false;
                }
            }
        }

        private string GetStatusMessage(SoftwareInfo item)
        {
            return item.InstallerType switch
            {
                "appx" => $"正在安装Microsoft应用: {item.Name}",
                "batch" => $"正在执行: {item.Name}",
                "migrate_users" => $"正在迁移用户文件夹: {item.Name}",
                "inf_driver" => $"正在安装驱动: {item.Name}",
                _ => item.IsArchive ? $"检测到压缩包: {item.Name}" : $"正在安装: {item.Name}"
            };
        }

        private List<SoftwareInfo> BuildInstallList(DeploymentPlan plan, Dictionary<string, string> userSelections)
        {
            var list = new List<SoftwareInfo>();

            if (plan.MigrateUsers?.Enabled == true
                && userSelections.TryGetValue("migrate_users", out var migrateValue)
                && migrateValue == "true")
            {
                list.Add(CreateSoftwareInfo(
                    AppConstants.Paths.ScriptsDir,
                    "MigrateUsersToD",
                    "迁移用户文件夹至D盘",
                    plan.MigrateUsers.Order,
                    AppConstants.Install.InstallerTypeMigrateUsers));
            }

            if (plan.MsApps?.Enabled == true && plan.MsApps.Apps != null)
            {
                foreach (var app in plan.MsApps.Apps.OrderBy(a => a.Order))
                {
                    list.Add(new SoftwareInfo
                    {
                        Name = app.Name,
                        Category = AppConstants.Paths.MsAppsDir,
                        File = app.Directory,
                        InstallerType = AppConstants.Install.InstallerTypeAppx,
                        TimeoutSeconds = _appConfigProvider.MsAppsTimeoutSeconds,
                        Order = app.Order
                    });
                }
            }

            foreach (var sw in plan.Software.OrderBy(s => s.Order))
            {
                list.Add(CreateSoftwareInfo(sw.Category, sw.File, sw.Name, sw.Order));
            }

            AddOptionalSelection(list, plan.Optional?.Browser, userSelections, "browser");
            AddOptionalSelection(list, plan.Optional?.Wps, userSelections, "wps");
            AddOptionalSelection(list, plan.Optional?.InputMethod, userSelections, "input_method");
            AddOptionalSelection(list, plan.Optional?.Driver, userSelections, "driver");

            if (plan.FinalSteps?.Activation != null)
            {
                list.Add(CreateSoftwareInfo(
                    plan.FinalSteps.Activation.Category,
                    plan.FinalSteps.Activation.File,
                    plan.FinalSteps.Activation.Name,
                    plan.FinalSteps.Activation.Order));
            }

            if (plan.FinalSteps?.Dotnet != null)
            {
                list.Add(CreateSoftwareInfo(
                    plan.FinalSteps.Dotnet.Category,
                    plan.FinalSteps.Dotnet.File,
                    plan.FinalSteps.Dotnet.Name,
                    plan.FinalSteps.Dotnet.Order));
            }

            if (plan.FinalSteps?.ContextMenuOptimize?.Enabled == true)
            {
                list.Add(CreateSoftwareInfo(
                    plan.FinalSteps.ContextMenuOptimize.Category,
                    plan.FinalSteps.ContextMenuOptimize.File,
                    plan.FinalSteps.ContextMenuOptimize.Name,
                    plan.FinalSteps.ContextMenuOptimize.Order,
                    "batch"));
            }

            if (plan.FinalSteps?.TimeSync?.Enabled == true)
            {
                list.Add(CreateSoftwareInfo(
                    plan.FinalSteps.TimeSync.Category,
                    plan.FinalSteps.TimeSync.File,
                    plan.FinalSteps.TimeSync.Name,
                    plan.FinalSteps.TimeSync.Order,
                    "batch"));
            }

            AddStepSelection(list, plan.FinalSteps?.Security, userSelections, "security");

            return list.OrderBy(s => s.Order).ToList();
        }

        private void AddOptionalSelection(List<SoftwareInfo> list, OptionalItemBase? optionalItem, Dictionary<string, string> userSelections, string selectionKey)
        {
            if (optionalItem == null) return;
            if (!userSelections.TryGetValue(selectionKey, out var selection) || string.IsNullOrEmpty(selection)) return;

            var option = optionalItem.Options.FirstOrDefault(o => o.Name == selection);
            if (option == null || string.IsNullOrEmpty(option.File)) return;

            var info = CreateSoftwareInfo(option.Category, option.File, option.Name, optionalItem.Order);
            info.RequiresActivation = option.RequiresActivation;
            list.Add(info);
        }

        private void AddStepSelection(List<SoftwareInfo> list, StepItem? step, Dictionary<string, string> userSelections, string selectionKey)
        {
            if (step == null) return;
            if (!userSelections.TryGetValue(selectionKey, out var selection) || string.IsNullOrEmpty(selection)) return;

            var option = step.Options?.FirstOrDefault(o => o.Name == selection);
            if (option == null || string.IsNullOrEmpty(option.File)) return;

            var info = CreateSoftwareInfo(option.Category, option.File, option.Name, step.Order);
            info.RequiresActivation = option.RequiresActivation;
            list.Add(info);
        }

        private SoftwareInfo CreateSoftwareInfo(string category, string file, string name, int order, string? installerType = null)
        {
            var config = _configService.GetSoftwareConfig(category, file);
            var archiveType = DetectArchiveType(file);

            return new SoftwareInfo
            {
                Name = name,
                Category = category,
                File = file,
                SilentArgs = config?.SilentArgs ?? "",
                InstallerType = !string.IsNullOrEmpty(installerType) ? installerType
                    : !string.IsNullOrEmpty(config?.InstallerType) ? config.InstallerType
                    : (archiveType ?? "nsis"),
                CommandPrefix = config?.CommandPrefix ?? "",
                WaitForExit = config?.WaitForExit ?? true,
                TimeoutSeconds = config?.TimeoutSeconds > 0 ? Math.Max(config.TimeoutSeconds, _appConfigProvider.MinTimeoutSeconds) : _appConfigProvider.DefaultTimeoutSeconds,
                Order = order,
                IsArchive = archiveType != null,
                ArchiveType = archiveType ?? "",
                InfFile = config?.InfFile ?? ""
            };
        }

        private string? DetectArchiveType(string fileName)
        {
            if (string.IsNullOrEmpty(fileName)) return null;

            if (fileName.EndsWith(".tar.gz", StringComparison.OrdinalIgnoreCase)) return "tar_gz";
            if (fileName.EndsWith(".tgz", StringComparison.OrdinalIgnoreCase)) return "tar_gz";

            var ext = Path.GetExtension(fileName).ToLowerInvariant();

            return ext switch
            {
                ".zip" => "zip",
                ".rar" => "rar",
                ".7z" => "7z",
                ".tar" => "tar",
                ".gz" => "gz",
                _ => null
            };
        }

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

        private async Task<InstallResult> MigrateUsersAsync(SoftwareInfo item, CancellationToken ct)
        {
            var migrator = new FolderMigrator(_logService);
            string dstBase = Path.Combine("D:\\Users", Environment.UserName);

            var migrationResult = await migrator.MigrateAsync(dstBase, ct).ConfigureAwait(false);

            var result = new InstallResult
            {
                SoftwareName = item.Name,
                FileName = item.File,
                StartTime = DateTime.Now,
                EndTime = DateTime.Now,
                ExitCode = migrationResult.Success ? 0 : 1,
                Status = migrationResult.Success ? InstallStatus.Success : InstallStatus.Failed,
                Message = migrationResult.Success
                    ? $"迁移完成（{migrationResult.Folders.Count(f => f.SymlinkCreated)} 个符号链接）"
                    : migrationResult.ErrorMessage
            };

            return result;
        }

        private async Task<InstallResult> InstallMsAppAsync(SoftwareInfo app, CancellationToken ct)
        {
            var scriptPath = Path.Combine(DataPath, AppConstants.Paths.FilesDir, AppConstants.Paths.MsAppsDir, "Install-MsApps.ps1");
            var appPath = Path.Combine(DataPath, AppConstants.Paths.FilesDir, AppConstants.Paths.MsAppsDir, app.File);

            if (!File.Exists(scriptPath))
            {
                return CreateFailedResult(app, "安装脚本不存在");
            }

            if (!Directory.Exists(appPath))
            {
                return CreateFailedResult(app, $"应用目录不存在: {app.File}");
            }

            var filesPath = Path.Combine(DataPath, AppConstants.Paths.FilesDir);
            var scriptCommand = $"& \"{scriptPath}\" -Apps {app.File} -DataPath \"{filesPath}\" -JsonOutput";
            var encodedCommand = Convert.ToBase64String(Encoding.Unicode.GetBytes(scriptCommand));

            var startInfo = new ProcessStartInfo
            {
                FileName = "powershell.exe",
                Arguments = $"-NoProfile -ExecutionPolicy Bypass -EncodedCommand {encodedCommand}",
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true
            };

            return await ExecuteProcessAsync(app, startInfo, "安装成功", "安装", ct).ConfigureAwait(false);
        }

        private async Task<InstallResult> OpenTextFileAsync(SoftwareInfo item, CancellationToken ct)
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
                var txtPath = Path.Combine(DataPath, AppConstants.Paths.FilesDir, item.File);

                if (!File.Exists(txtPath))
                {
                    result.Status = InstallStatus.Failed;
                    result.Message = $"文件不存在：{txtPath}";
                    _logService.LogWarning($"文本文件不存在：{txtPath}");
                    return result;
                }

                Process.Start(new ProcessStartInfo
                {
                    FileName = "notepad.exe",
                    Arguments = txtPath,
                    UseShellExecute = true
                })?.Dispose();

                result.Status = InstallStatus.Success;
                result.Message = "已打开文本文件";
                _logService.LogInfo($"已打开文本文件: {txtPath}");
            }
            catch (Exception ex)
            {
                result.Status = InstallStatus.Failed;
                result.Message = $"打开文件失败: {ex.Message}";
                _logService.LogError($"打开文本文件失败: {ex.Message}");
            }

            result.EndTime = DateTime.Now;
            return result;
        }

        private async Task<InstallResult> ExecuteBatchScriptAsync(SoftwareInfo script, CancellationToken ct)
        {
            var scriptPath = Path.Combine(DataPath, AppConstants.Paths.FilesDir, AppConstants.Paths.ScriptsDir, script.File);

            if (!File.Exists(scriptPath))
            {
                return CreateFailedResult(script, "脚本文件不存在");
            }

            var startInfo = new ProcessStartInfo
            {
                FileName = "cmd.exe",
                Arguments = $"/c \"\"{scriptPath}\"\"",
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true
            };

            return await ExecuteProcessAsync(script, startInfo, "执行成功", "执行", ct).ConfigureAwait(false);
        }

        private async Task<InstallResult> InstallSoftwareAsync(SoftwareInfo software, CancellationToken ct)
        {
            var filePath = Path.Combine(DataPath, AppConstants.Paths.FilesDir, software.Category, software.File);

            if (!File.Exists(filePath))
            {
                return CreateFailedResult(software, "安装文件不存在");
            }

            if (software.IsArchive)
            {
                return new InstallResult
                {
                    SoftwareName = software.Name,
                    FileName = software.File,
                    StartTime = DateTime.Now,
                    EndTime = DateTime.Now,
                    ArchiveType = software.ArchiveType,
                    Status = InstallStatus.ManualRequired,
                    Message = $"压缩包需手动解压运行 [{software.ArchiveType}]",
                    ExitCode = 0
                };
            }

            var startInfo = new ProcessStartInfo
            {
                FileName = filePath,
                Arguments = software.SilentArgs,
                UseShellExecute = false,
                CreateNoWindow = true
            };

            if (!string.IsNullOrEmpty(software.CommandPrefix))
            {
                var prefixParts = software.CommandPrefix.Split(' ', 2);
                startInfo.FileName = prefixParts[0];
                startInfo.Arguments = $"{(prefixParts.Length > 1 ? prefixParts[1] + " " : "")}\"{filePath}\" {software.SilentArgs}";
            }

            return await ExecuteProcessAsync(software, startInfo, "安装成功", "安装", ct).ConfigureAwait(false);
        }

        private async Task<InstallResult> InstallInfDriverAsync(SoftwareInfo driver, CancellationToken ct)
        {
            var driverPath = Path.Combine(DataPath, AppConstants.Paths.FilesDir, AppConstants.Paths.DriversDir, driver.File);

            if (!Directory.Exists(driverPath))
            {
                return CreateFailedResult(driver, $"驱动目录不存在: {driver.File}");
            }

            var infFile = driver.InfFile;
            if (string.IsNullOrEmpty(infFile))
            {
                var infFiles = Directory.GetFiles(driverPath, "*.inf", SearchOption.TopDirectoryOnly);
                if (infFiles.Length == 0)
                {
                    return CreateFailedResult(driver, "未找到INF文件");
                }
                infFile = Path.GetFileName(infFiles[0]);
            }

            var infPath = Path.Combine(driverPath, infFile);
            if (!File.Exists(infPath))
            {
                return CreateFailedResult(driver, $"INF文件不存在: {infFile}");
            }

            Log($"正在安装驱动: {driver.Name}");
            Log($"INF路径: {infPath}");

            var startInfo = new ProcessStartInfo
            {
                FileName = "pnputil.exe",
                Arguments = $"/add-driver \"{infPath}\" /install",
                UseShellExecute = true,
                CreateNoWindow = true,
                Verb = "runas"
            };

            var result = await ExecuteProcessAsync(driver, startInfo, "驱动安装成功", "驱动安装", ct).ConfigureAwait(false);
            Log($"驱动安装完成，退出码: {result.ExitCode}");
            return result;
        }

        private async Task<InstallResult> InstallWithRetryAsync(SoftwareInfo item, Func<SoftwareInfo, CancellationToken, Task<InstallResult>> installFunc, CancellationToken ct)
        {
            const int maxRetries = 2;
            InstallResult result = await installFunc(item, ct).ConfigureAwait(false);

            if (result.Status == InstallStatus.Failed && maxRetries > 0)
            {
                for (int attempt = 1; attempt <= maxRetries; attempt++)
                {
                    if (ct.IsCancellationRequested) break;

                    Log($"↻ 重试 ({attempt}/{maxRetries}): {item.Name}");
                    await Task.Delay(2000, ct).ConfigureAwait(false);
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
