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
    public class CustomDeploymentViewModel : ViewModelBase
    {
        private readonly IDeploymentConfigService _configService;
        private readonly IDialogService _dialogService;
        private readonly IDeploymentPlanBuilder _planBuilder;
        private readonly ICpuDetectionService _cpuDetectionService;

        public ObservableCollection<SelectableSoftware> CommonSoftware { get; } = new();
        public ObservableCollection<SelectableSoftware> MsApps { get; } = new();
        public ObservableCollection<SelectableSoftware> Scripts { get; } = new();

        private IntelDriverSupport _driverSupport = new();
        private CustomDeploymentConfig? _config;
        private bool _loadFailed;
        private string _selectedCountText = "已选择 0 项";
        private bool _deploymentExecuted;

        public string SelectedCountText { get => _selectedCountText; set => SetProperty(ref _selectedCountText, value); }
        public string DriverStatusText => _driverSupport.StatusMessage;
        public bool DriverCanInstall => _driverSupport.CanInstall;
        public bool LoadFailed => _loadFailed;
        public bool DeploymentExecuted { get => _deploymentExecuted; private set => SetProperty(ref _deploymentExecuted, value); }

        public List<string> DriverOptions { get; private set; } = new();
        private int _driverSelectedIndex;
        public int DriverSelectedIndex { get => _driverSelectedIndex; set { if (SetProperty(ref _driverSelectedIndex, value)) UpdateSelectedCount(); } }

        public List<string> BrowserOptions { get; private set; } = new();
        private int _browserSelectedIndex;
        public int BrowserSelectedIndex { get => _browserSelectedIndex; set { if (SetProperty(ref _browserSelectedIndex, value)) UpdateSelectedCount(); } }
        public List<string> WpsOptions { get; private set; } = new();
        private int _wpsSelectedIndex;
        public int WpsSelectedIndex { get => _wpsSelectedIndex; set { if (SetProperty(ref _wpsSelectedIndex, value)) UpdateSelectedCount(); } }
        public List<string> InputMethodOptions { get; private set; } = new();
        private int _inputMethodSelectedIndex;
        public int InputMethodSelectedIndex { get => _inputMethodSelectedIndex; set { if (SetProperty(ref _inputMethodSelectedIndex, value)) UpdateSelectedCount(); } }
        public List<string> SecurityOptions { get; private set; } = new();
        private int _securitySelectedIndex;
        public int SecuritySelectedIndex { get => _securitySelectedIndex; set { if (SetProperty(ref _securitySelectedIndex, value)) UpdateSelectedCount(); } }
        public List<string> ActivationOptions { get; private set; } = new();
        private int _activationSelectedIndex;
        public int ActivationSelectedIndex { get => _activationSelectedIndex; set { if (SetProperty(ref _activationSelectedIndex, value)) UpdateSelectedCount(); } }

        private readonly (List<string> Options, Func<int> GetIndex, Action<int> SetIndex)[] _comboBoxOptions;

        private bool _migrateUsers;
        public bool MigrateUsers { get => _migrateUsers; set { if (SetProperty(ref _migrateUsers, value)) UpdateSelectedCount(); } }

        public ICommand ExecuteCommand { get; }

        public CustomDeploymentViewModel(
            IDeploymentConfigService configService,
            ICpuDetectionService cpuDetectionService,
            IDialogService dialogService,
            IDeploymentPlanBuilder planBuilder)
        {
            _configService = configService;
            _dialogService = dialogService;
            _planBuilder = planBuilder;
            _cpuDetectionService = cpuDetectionService;

            ExecuteCommand = new RelayCommand(_ => ExecuteDeployment());

            _comboBoxOptions = new (List<string>, Func<int>, Action<int>)[]
            {
                (BrowserOptions, () => BrowserSelectedIndex, v => BrowserSelectedIndex = v),
                (WpsOptions, () => WpsSelectedIndex, v => WpsSelectedIndex = v),
                (InputMethodOptions, () => InputMethodSelectedIndex, v => InputMethodSelectedIndex = v),
                (SecurityOptions, () => SecuritySelectedIndex, v => SecuritySelectedIndex = v),
                (ActivationOptions, () => ActivationSelectedIndex, v => ActivationSelectedIndex = v),
            };

            if (!LoadSoftware())
            {
                _loadFailed = true;
                return;
            }

            InitializeDriverOptions();
            UpdateSelectedCount();

            foreach (var item in CommonSoftware)
                item.PropertyChanged += (s, e) => UpdateSelectedCount();
            foreach (var item in MsApps)
                item.PropertyChanged += (s, e) => UpdateSelectedCount();
            foreach (var item in Scripts)
                item.PropertyChanged += (s, e) => UpdateSelectedCount();
        }

        private bool LoadSoftware()
        {
            _config = _configService.GetCustomDeploymentConfig();

            if (_config == null)
            {
                return false;
            }

            foreach (var sw in _config.CommonSoftware.OrderBy(s => s.Order))
                CommonSoftware.Add(new SelectableSoftware { Name = sw.Name, Category = sw.Category, File = sw.File, Order = sw.Order });

            foreach (var app in _config.MsApps.OrderBy(a => a.Order))
                MsApps.Add(new SelectableSoftware { Name = app.Name, Category = app.Category, File = app.File, InstallerType = app.InstallerType ?? "appx", Order = app.Order });

            foreach (var script in _config.Scripts.OrderBy(s => s.Order))
                Scripts.Add(new SelectableSoftware { Name = script.Name, Category = script.Category, File = script.File, InstallerType = script.InstallerType ?? "batch", Order = script.Order });

            var optionalComponents = new[]
            {
                _config.OptionalComponents?.Browser?.Options,
                _config.OptionalComponents?.Wps?.Options,
                _config.OptionalComponents?.InputMethod?.Options,
                _config.OptionalComponents?.Security?.Options,
                _config.OptionalComponents?.Activation?.Options,
            };
            for (int i = 0; i < _comboBoxOptions.Length && i < optionalComponents.Length; i++)
            {
                LoadComboBoxOptions(_comboBoxOptions[i].Options, optionalComponents[i]);
            }

            return true;
        }

        private void LoadComboBoxOptions(List<string> target, List<OptionalComponentOption>? options)
        {
            if (options != null)
            {
                foreach (var opt in options)
                    target.Add(opt.Name);
            }
        }

        private void InitializeDriverOptions()
        {
            try
            {
                _driverSupport = _cpuDetectionService.CheckIntelDriverSupport();
            }
            catch (Exception ex)
            {
                _driverSupport = new IntelDriverSupport { StatusMessage = $"检测失败: {ex.Message}" };
            }

            if (_driverSupport.CanInstall)
            {
                DriverOptions.Add(AppConstants.Drivers.SkipDriverOption);
                DriverOptions.Add(AppConstants.Drivers.InstallDriverOption);
                DriverSelectedIndex = 0;
            }
            else
            {
                DriverOptions.Add("不支持");
                DriverSelectedIndex = 0;
            }

            OnPropertyChanged(nameof(DriverStatusText));
            OnPropertyChanged(nameof(DriverCanInstall));
            OnPropertyChanged(nameof(DriverOptions));
        }

        public void UpdateSelectedCount()
        {
            var count = CommonSoftware.Count(s => s.IsSelected) +
                       MsApps.Count(s => s.IsSelected) +
                       Scripts.Count(s => s.IsSelected);

            if (MigrateUsers) count++;

            SelectedCountText = $"已选择 {count} 项";
        }

        private void ExecuteDeployment()
        {
            if (_loadFailed) return;

            var comboBoxKeys = new[] { AppConstants.ComponentKeys.Browser, AppConstants.ComponentKeys.Wps, AppConstants.ComponentKeys.InputMethod, AppConstants.ComponentKeys.Security, "activation" };
            var comboBoxSelections = new Dictionary<string, int>();
            for (var i = 0; i < _comboBoxOptions.Length; i++)
                comboBoxSelections[comboBoxKeys[i]] = _comboBoxOptions[i].GetIndex();

            var installDriver = DriverSelectedIndex == 1;
            var migrateUsers = MigrateUsers;

            var config = _config ?? throw new InvalidOperationException("自定义部署配置未加载");
            var plan = _planBuilder.BuildFromCustomDeployment(
                config,
                CommonSoftware.Where(s => s.IsSelected).ToList(),
                MsApps.Where(s => s.IsSelected).ToList(),
                Scripts.Where(s => s.IsSelected).ToList(),
                _driverSupport,
                installDriver,
                comboBoxSelections,
                migrateUsers);

            if (plan.Software.Count == 0 && plan.MsApps?.Apps?.Count == 0 && plan.MigrateUsers?.Enabled != true)
            {
                _dialogService.ShowError("请至少选择一项要安装的软件", "提示");
                return;
            }

            var userSelections = new Dictionary<string, string>();
            if (migrateUsers)
            {
                userSelections["migrate_users"] = "true";
            }
            _dialogService.ShowDeploymentProgress(plan, userSelections);
            DeploymentExecuted = true;
        }
    }
}
