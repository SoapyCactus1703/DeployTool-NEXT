using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.Versioning;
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
    public partial class InstallExecutor : IInstallExecutor, IDisposable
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
                        AppConstants.Install.InstallerTypeAppx => await InstallWithRetryAsync(item, InstallMsAppAsync, _cts.Token).ConfigureAwait(false),
                        AppConstants.Install.InstallerTypeBatch => await ExecuteBatchScriptAsync(item, _cts.Token).ConfigureAwait(false),
                        AppConstants.Install.InstallerTypeMigrateUsers => await MigrateUsersAsync(item, _cts.Token).ConfigureAwait(false),
                        AppConstants.Install.InstallerTypeOpenTxt => await OpenTextFileAsync(item, _cts.Token).ConfigureAwait(false),
                        AppConstants.Install.InstallerTypeInfDriver => await InstallInfDriverAsync(item, _cts.Token).ConfigureAwait(false),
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

        private List<SoftwareInfo> BuildInstallList(DeploymentPlan plan, Dictionary<string, string> userSelections)
        {
            var list = new List<SoftwareInfo>();

            AddMigrateUsersStep(list, plan, userSelections);
            AddMsAppsSteps(list, plan);
            AddSoftwareSteps(list, plan);

            AddOptionalSelection(list, plan.Optional?.Browser, userSelections, AppConstants.ComponentKeys.Browser);
            AddOptionalSelection(list, plan.Optional?.Wps, userSelections, AppConstants.ComponentKeys.Wps);
            AddOptionalSelection(list, plan.Optional?.InputMethod, userSelections, AppConstants.ComponentKeys.InputMethod);
            AddOptionalSelection(list, plan.Optional?.Driver, userSelections, AppConstants.ComponentKeys.Driver);

            AddFinalSteps(list, plan, userSelections);

            return list.OrderBy(s => s.Order).ToList();
        }

        private void AddMigrateUsersStep(List<SoftwareInfo> list, DeploymentPlan plan, Dictionary<string, string> userSelections)
        {
            if (plan.MigrateUsers?.Enabled == true
                && userSelections.TryGetValue(AppConstants.Install.InstallerTypeMigrateUsers, out var migrateValue)
                && migrateValue == "true")
            {
                list.Add(CreateSoftwareInfo(
                    AppConstants.Paths.ScriptsDir,
                    "MigrateUsersToD",
                    "迁移用户文件夹至D盘",
                    plan.MigrateUsers.Order,
                    AppConstants.Install.InstallerTypeMigrateUsers));
            }
        }

        private void AddMsAppsSteps(List<SoftwareInfo> list, DeploymentPlan plan)
        {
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
        }

        private void AddSoftwareSteps(List<SoftwareInfo> list, DeploymentPlan plan)
        {
            foreach (var sw in plan.Software.OrderBy(s => s.Order))
            {
                list.Add(CreateSoftwareInfo(sw.Category, sw.File, sw.Name, sw.Order));
            }
        }

        private void AddFinalSteps(List<SoftwareInfo> list, DeploymentPlan plan, Dictionary<string, string> userSelections)
        {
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
                    AppConstants.Install.InstallerTypeBatch));
            }

            if (plan.FinalSteps?.TimeSync?.Enabled == true)
            {
                list.Add(CreateSoftwareInfo(
                    plan.FinalSteps.TimeSync.Category,
                    plan.FinalSteps.TimeSync.File,
                    plan.FinalSteps.TimeSync.Name,
                    plan.FinalSteps.TimeSync.Order,
                    AppConstants.Install.InstallerTypeBatch));
            }

            AddStepSelection(list, plan.FinalSteps?.Security, userSelections, AppConstants.ComponentKeys.Security);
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
                    : (archiveType ?? AppConstants.Install.InstallerTypeDefault),
                CommandPrefix = config?.CommandPrefix ?? "",
                WaitForExit = config?.WaitForExit ?? true,
                TimeoutSeconds = config?.TimeoutSeconds > 0 ? Math.Max(config.TimeoutSeconds, _appConfigProvider.MinTimeoutSeconds) : _appConfigProvider.DefaultTimeoutSeconds,
                Order = order,
                IsArchive = archiveType != null,
                ArchiveType = archiveType ?? "",
                InfFile = config?.InfFile ?? ""
            };
        }
    }
}
