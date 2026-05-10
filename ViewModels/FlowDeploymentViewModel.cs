using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows.Input;
using SmartDeployTool.Constants;
using SmartDeployTool.Models;
using SmartDeployTool.Services;

namespace SmartDeployTool.ViewModels
{
    public class FlowDeploymentViewModel : ViewModelBase
    {
        private readonly IDeploymentConfigService _configService;
        private readonly IDialogService _dialogService;
        private readonly ICpuDetectionService _cpuDetectionService;
        private readonly DeploymentPlan _plan;
        private IntelDriverSupport? _cachedDriverSupport;

        public Dictionary<string, string> UserSelections { get; } = new();
        public ObservableCollection<string> StepsOverview { get; } = new();
        public ObservableCollection<OptionGroupViewModel> OptionGroups { get; } = new();
        public string PlanName => _plan.Name;
        public string PlanDescription => _plan.Description;
        public string PlanVersion => $"版本: {_plan.Version}";
        public string IconLetter => _plan.Name.Length > 0 ? _plan.Name[0].ToString() : "?";

        public ICommand ExecuteCommand { get; }
        public ICommand ViewDetailsCommand { get; }
        public bool DeploymentExecuted { get; private set; }

        public FlowDeploymentViewModel(
            IDeploymentConfigService configService,
            DeploymentPlan plan,
            ICpuDetectionService cpuDetectionService,
            IDialogService dialogService)
        {
            _configService = configService;
            _dialogService = dialogService;
            _cpuDetectionService = cpuDetectionService;
            _plan = plan;

            ExecuteCommand = new RelayCommand(_ => ExecuteDeployment());
            ViewDetailsCommand = new RelayCommand(_ => ViewDetails());

            BuildStepsOverview();
            InitializeUserSelections();
            BuildOptionGroups();
        }

        private void BuildStepsOverview()
        {
            var steps = new List<(bool condition, string label)>
            {
                (_plan.MigrateUsers?.Enabled == true, "迁移用户文件夹至D盘（可选）"),
                (_plan.MsApps?.Enabled == true && _plan.MsApps.Apps != null, $"Microsoft应用 ({_plan.MsApps?.Apps?.Count ?? 0}个)"),
                (_plan.Software?.Any() == true, $"常规软件 ({_plan.Software?.Count ?? 0}个)"),
                (_plan.Optional?.Browser != null, "浏览器选择"),
                (_plan.Optional?.Wps != null, "WPS Office选择"),
                (_plan.Optional?.InputMethod != null, "输入法选择"),
                (_plan.Optional?.Driver != null, "显卡驱动选择"),
                (_plan.FinalSteps?.Activation != null, "系统激活"),
                (_plan.FinalSteps?.Dotnet != null, ".NET运行时"),
                (_plan.FinalSteps?.ContextMenuOptimize?.Enabled == true, "右键菜单优化"),
                (_plan.FinalSteps?.TimeSync?.Enabled == true, "时间校准"),
                (_plan.FinalSteps?.Security != null, "安全软件选择")
            };

            foreach (var step in steps.Where(s => s.condition).Select(s => s.label))
            {
                StepsOverview.Add(step);
            }
        }

        private void InitializeUserSelections()
        {
            if (_plan.MigrateUsers?.Enabled == true)
            {
                UserSelections["migrate_users"] = "false";
            }

            InitializeOptionalSelection(AppConstants.ComponentKeys.Browser, _plan.Optional?.Browser);
            InitializeOptionalSelection(AppConstants.ComponentKeys.Wps, _plan.Optional?.Wps);
            InitializeOptionalSelection(AppConstants.ComponentKeys.InputMethod, _plan.Optional?.InputMethod);

            if (_plan.Optional?.Driver != null)
            {
                InitializeDriverSelection();
            }

            InitializeStepSelection(AppConstants.ComponentKeys.Security, _plan.FinalSteps?.Security);
        }

        private void InitializeOptionalSelection(string key, OptionalItemBase? optionalItem)
        {
            if (optionalItem?.Options == null || optionalItem.Options.Count == 0) return;
            UserSelections[key] = optionalItem.Options[0].Name;
        }

        private void InitializeStepSelection(string key, StepItem? step)
        {
            if (step?.Options == null || step.Options.Count == 0) return;
            UserSelections[key] = step.Options[0].Name;
        }

        private IntelDriverSupport GetDriverSupport()
        {
            if (_cachedDriverSupport != null) return _cachedDriverSupport;
            try
            {
                _cachedDriverSupport = _cpuDetectionService.CheckIntelDriverSupport();
            }
            catch (Exception ex)
            {
                _cachedDriverSupport = new IntelDriverSupport { StatusMessage = $"检测失败: {ex.Message}" };
            }
            return _cachedDriverSupport;
        }

        private void InitializeDriverSelection()
        {
            var driverSupport = GetDriverSupport();

            if (driverSupport.CanInstall)
            {
                UserSelections[AppConstants.ComponentKeys.Driver] = "不安装驱动";
            }
            else
            {
                UserSelections[AppConstants.ComponentKeys.Driver] = "不安装驱动";
            }
        }

        public void SetSelection(string key, string value)
        {
            UserSelections[key] = value;
        }

        public (bool HasOptions, List<(string Key, string Prompt, List<string> Options, int SelectedIndex, bool IsDriver, string DriverStatus, bool DriverCanInstall, string RecommendedDriver)> OptionGroups) GetOptionGroups()
        {
            var groups = new List<(string Key, string Prompt, List<string> Options, int SelectedIndex, bool IsDriver, string DriverStatus, bool DriverCanInstall, string RecommendedDriver)>();

            if (_plan.MigrateUsers?.Enabled == true)
            {
                groups.Add(("migrate_users", _plan.MigrateUsers.Prompt ?? "是否迁移用户文件夹至D盘？", new List<string> { "启用迁移" }, 0, false, "", false, ""));
            }

            AddOptionalGroup(groups, AppConstants.ComponentKeys.Browser, _plan.Optional?.Browser);
            AddOptionalGroup(groups, AppConstants.ComponentKeys.Wps, _plan.Optional?.Wps);
            AddOptionalGroup(groups, AppConstants.ComponentKeys.InputMethod, _plan.Optional?.InputMethod);

            if (_plan.Optional?.Driver != null)
            {
                var driverSupport = GetDriverSupport();

                var driverOptions = driverSupport.CanInstall
                    ? new List<string> { AppConstants.Drivers.InstallDriverOption, AppConstants.Drivers.SkipDriverOption }
                    : new List<string> { "不支持" };

                groups.Add((AppConstants.ComponentKeys.Driver, _plan.Optional.Driver.Prompt ?? "显卡驱动", driverOptions, 0, true, driverSupport.StatusMessage, driverSupport.CanInstall, driverSupport.RecommendedDriver ?? ""));
            }

            AddStepGroup(groups, AppConstants.ComponentKeys.Security, _plan.FinalSteps?.Security);

            return (groups.Count > 0, groups);
        }

        private void AddOptionalGroup(List<(string Key, string Prompt, List<string> Options, int SelectedIndex, bool IsDriver, string DriverStatus, bool DriverCanInstall, string RecommendedDriver)> groups, string key, OptionalItemBase? optionalItem)
        {
            if (optionalItem?.Options == null || optionalItem.Options.Count == 0) return;

            var options = optionalItem.Options.Select(o => o.Name).ToList();
            groups.Add((key, optionalItem.Prompt, options, 0, false, "", false, ""));
        }

        private void AddStepGroup(List<(string Key, string Prompt, List<string> Options, int SelectedIndex, bool IsDriver, string DriverStatus, bool DriverCanInstall, string RecommendedDriver)> groups, string key, StepItem? step)
        {
            if (step?.Options == null || step.Options.Count == 0) return;

            var options = step.Options.Select(o => o.Name).ToList();
            groups.Add((key, step.Prompt ?? key, options, 0, false, "", false, ""));
        }

        private void BuildOptionGroups()
        {
            if (_plan.MigrateUsers?.Enabled == true)
            {
                var group = new OptionGroupViewModel
                {
                    Key = "migrate_users",
                    Prompt = _plan.MigrateUsers.Prompt ?? "是否迁移用户文件夹至D盘？",
                    Type = OptionType.ToggleSwitch,
                    Description = "将新用户配置文件路径重定向至D:\\Users，需确保D盘存在"
                };
                group.PropertyChanged += (s, e) =>
                {
                    if (e.PropertyName == nameof(OptionGroupViewModel.IsChecked))
                        SetSelection("migrate_users", group.IsChecked ? "true" : "false");
                };
                OptionGroups.Add(group);
            }

            AddOptionalOptionGroup(AppConstants.ComponentKeys.Browser, _plan.Optional?.Browser);
            AddOptionalOptionGroup(AppConstants.ComponentKeys.Wps, _plan.Optional?.Wps);
            AddOptionalOptionGroup(AppConstants.ComponentKeys.InputMethod, _plan.Optional?.InputMethod);

            if (_plan.Optional?.Driver != null)
            {
                AddDriverOptionGroup();
            }

            AddStepOptionGroup(AppConstants.ComponentKeys.Security, _plan.FinalSteps?.Security);
        }

        private void AddDriverOptionGroup()
        {
            var driverSupport = GetDriverSupport();

            var driverOptions = driverSupport.CanInstall
                ? new List<string> { AppConstants.Drivers.SkipDriverOption, AppConstants.Drivers.InstallDriverOption }
                : new List<string> { "不支持" };

            var group = new OptionGroupViewModel
            {
                Key = AppConstants.ComponentKeys.Driver,
                Prompt = _plan.Optional?.Driver?.Prompt ?? "显卡驱动",
                Type = OptionType.DriverComboBox,
                DriverStatus = driverSupport.StatusMessage,
                DriverCanInstall = driverSupport.CanInstall
            };
            foreach (var opt in driverOptions)
                group.Options.Add(opt);
            group.SelectedIndex = 0;
            group.PropertyChanged += (s, e) =>
            {
                if (e.PropertyName == nameof(OptionGroupViewModel.SelectedIndex) && group.SelectedIndex >= 0)
                {
                    var selected = group.Options[group.SelectedIndex];
                    if (selected == AppConstants.Drivers.InstallDriverOption)
                    {
                        SetSelection(AppConstants.ComponentKeys.Driver, driverSupport.RecommendedDriver == AppConstants.Drivers.Intel6to12GenKey
                            ? "Intel显卡驱动 (6-12代)"
                            : "Intel显卡驱动 (3-5代)");
                    }
                    else
                    {
                        SetSelection(AppConstants.ComponentKeys.Driver, selected);
                    }
                }
            };
            OptionGroups.Add(group);
        }

        private void AddOptionalOptionGroup(string key, OptionalItemBase? optionalItem)
        {
            if (optionalItem?.Options == null || optionalItem.Options.Count == 0) return;

            var group = new OptionGroupViewModel
            {
                Key = key,
                Prompt = optionalItem.Prompt,
                Type = OptionType.ComboBox
            };
            foreach (var opt in optionalItem.Options.Select(o => o.Name))
                group.Options.Add(opt);
            group.SelectedIndex = 0;
            group.PropertyChanged += (s, e) =>
            {
                if (e.PropertyName == nameof(OptionGroupViewModel.SelectedIndex) && group.SelectedIndex >= 0)
                    SetSelection(key, group.Options[group.SelectedIndex]);
            };
            OptionGroups.Add(group);
        }

        private void AddStepOptionGroup(string key, StepItem? step)
        {
            if (step?.Options == null || step.Options.Count == 0) return;

            var group = new OptionGroupViewModel
            {
                Key = key,
                Prompt = step.Prompt ?? key,
                Type = OptionType.ComboBox
            };
            foreach (var opt in step.Options.Select(o => o.Name))
                group.Options.Add(opt);
            group.SelectedIndex = 0;
            group.PropertyChanged += (s, e) =>
            {
                if (e.PropertyName == nameof(OptionGroupViewModel.SelectedIndex) && group.SelectedIndex >= 0)
                    SetSelection(key, group.Options[group.SelectedIndex]);
            };
            OptionGroups.Add(group);
        }

        private void ExecuteDeployment()
        {
            if (!_configService.CheckSystemRequirement(_plan.Type, out var message))
            {
                _dialogService.ShowError(message, "系统要求不满足");
                return;
            }

            if (!string.IsNullOrEmpty(message))
            {
                if (!_dialogService.ShowConfirm(message + "\n\n是否继续？", "提示"))
                {
                    return;
                }
            }

            DeploymentExecuted = true;
            _dialogService.ShowDeploymentProgress(_plan, UserSelections);
        }

        private void ViewDetails()
        {
            var items = GetSoftwareDisplayItems();
            _dialogService.ShowDeploymentDetailDialog(_plan.Name, items);
        }

        private List<SoftwareDisplayItem> GetSoftwareDisplayItems()
        {
            var items = new List<SoftwareDisplayItem>();

            AddRequiredDisplayItems(items);
            AddOptionalDisplayItems(items);
            AddFinalStepDisplayItems(items);

            return items.OrderBy(i => i.Order).ToList();
        }

        private void AddRequiredDisplayItems(List<SoftwareDisplayItem> items)
        {
            if (_plan.MigrateUsers?.Enabled == true)
            {
                items.Add(new SoftwareDisplayItem { Order = _plan.MigrateUsers.Order, Name = "迁移用户文件夹至D盘", Category = "系统配置", Status = "可选" });
            }

            if (_plan.MsApps?.Enabled == true && _plan.MsApps.Apps != null)
            {
                foreach (var app in _plan.MsApps.Apps.OrderBy(a => a.Order))
                {
                    items.Add(new SoftwareDisplayItem { Order = app.Order, Name = app.Name, Category = "Microsoft应用", Status = "必装" });
                }
            }

            if (_plan.Software != null)
            {
                foreach (var sw in _plan.Software.OrderBy(s => s.Order))
                {
                    items.Add(new SoftwareDisplayItem { Order = sw.Order, Name = sw.Name, Category = sw.Category, Status = "必装" });
                }
            }
        }

        private void AddOptionalDisplayItems(List<SoftwareDisplayItem> items)
        {
            var optionalEntries = new (OptionalItemBase? item, string name, string category, string status)[]
            {
                (_plan.Optional?.Browser, "浏览器", "可选", "用户选择"),
                (_plan.Optional?.Wps, "WPS Office", "可选", "用户选择"),
                (_plan.Optional?.InputMethod, "输入法", "可选", "用户选择"),
            };

            foreach (var entry in optionalEntries)
            {
                if (entry.item != null)
                {
                    items.Add(new SoftwareDisplayItem { Order = entry.item.Order, Name = entry.name, Category = entry.category, Status = entry.status });
                }
            }

            if (_plan.Optional?.Driver != null)
            {
                items.Add(new SoftwareDisplayItem { Order = _plan.Optional.Driver.Order, Name = "Intel显卡驱动", Category = "驱动", Status = "自动检测" });
            }
        }

        private void AddFinalStepDisplayItems(List<SoftwareDisplayItem> items)
        {
            var finalStepEntries = new (StepItem? item, string category)[]
            {
                (_plan.FinalSteps?.Activation, "系统激活"),
                (_plan.FinalSteps?.Dotnet, "运行时"),
            };

            foreach (var entry in finalStepEntries)
            {
                if (entry.item != null)
                {
                    items.Add(new SoftwareDisplayItem { Order = entry.item.Order, Name = entry.item.Name, Category = entry.category, Status = "必装" });
                }
            }

            if (_plan.FinalSteps?.ContextMenuOptimize?.Enabled == true)
            {
                items.Add(new SoftwareDisplayItem { Order = _plan.FinalSteps.ContextMenuOptimize.Order, Name = _plan.FinalSteps.ContextMenuOptimize.Name, Category = "优化脚本", Status = "必装" });
            }

            if (_plan.FinalSteps?.TimeSync?.Enabled == true)
            {
                items.Add(new SoftwareDisplayItem { Order = _plan.FinalSteps.TimeSync.Order, Name = _plan.FinalSteps.TimeSync.Name, Category = "优化脚本", Status = "必装" });
            }

            if (_plan.FinalSteps?.Security != null)
            {
                items.Add(new SoftwareDisplayItem { Order = _plan.FinalSteps.Security.Order, Name = "安全软件", Category = "可选", Status = "用户选择" });
            }
        }
    }
}
