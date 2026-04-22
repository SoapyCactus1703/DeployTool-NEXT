using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows;
using SmartDeployTool.Controls;
using SmartDeployTool.Models;
using SmartDeployTool.Services;

namespace SmartDeployTool.Views
{
    public partial class CustomDeploymentDialog : Window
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

        public CustomDeploymentDialog(IDeploymentConfigService configService, ICpuDetectionService cpuDetectionService, IDialogService dialogService, IDeploymentPlanBuilder planBuilder)
        {
            InitializeComponent();
            _configService = configService;
            _dialogService = dialogService;
            _planBuilder = planBuilder;
            _cpuDetectionService = cpuDetectionService;

            if (!LoadSoftware())
            {
                _loadFailed = true;
                Loaded += (_, _) => CustomDialogWindow.ShowError("自定义部署配置文件不存在或格式错误", "错误");
                return;
            }

            InitializeDriverOptions();
            UpdateSelectedCount();

            CommonSoftwareList.ItemsSource = CommonSoftware;
            MsAppsList.ItemsSource = MsApps;
            ScriptList.ItemsSource = Scripts;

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

            LoadComboBoxOptions(BrowserComboBox, _config.OptionalComponents?.Browser?.Options);
            LoadComboBoxOptions(WpsComboBox, _config.OptionalComponents?.Wps?.Options);
            LoadComboBoxOptions(InputMethodComboBox, _config.OptionalComponents?.InputMethod?.Options);
            LoadComboBoxOptions(SecurityComboBox, _config.OptionalComponents?.Security?.Options);
            LoadComboBoxOptions(ActivationComboBox, _config.OptionalComponents?.Activation?.Options);

            return true;
        }

        private void LoadComboBoxOptions(System.Windows.Controls.ComboBox comboBox, List<OptionalComponentOption>? options)
        {
            comboBox.Items.Clear();
            if (options != null)
            {
                foreach (var opt in options)
                    comboBox.Items.Add(opt.Name);
            }
            if (comboBox.Items.Count > 0)
                comboBox.SelectedIndex = 0;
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
            DriverStatusText.Text = _driverSupport.StatusMessage;

            if (_driverSupport.CanInstall)
            {
                DriverComboBox.Items.Add("安装驱动");
                DriverComboBox.Items.Add("不安装驱动");
                DriverComboBox.SelectedIndex = 0;
            }
            else
            {
                DriverComboBox.Items.Add("不支持");
                DriverComboBox.SelectedIndex = 0;
                DriverComboBox.IsEnabled = false;
            }
        }

        private void UpdateSelectedCount()
        {
            var count = CommonSoftware.Count(s => s.IsSelected) +
                       MsApps.Count(s => s.IsSelected) +
                       Scripts.Count(s => s.IsSelected);

            var comboCount = 0;
            if (BrowserComboBox.SelectedIndex >= 0) comboCount++;
            if (WpsComboBox.SelectedIndex >= 0) comboCount++;
            if (InputMethodComboBox.SelectedIndex >= 0) comboCount++;
            if (SecurityComboBox.SelectedIndex >= 0) comboCount++;
            if (DriverComboBox.SelectedIndex == 0 && _driverSupport.CanInstall) comboCount++;
            if (ActivationComboBox.SelectedIndex >= 0) comboCount++;
            if (MigrateUsersCheckBox.IsChecked == true) comboCount++;

            SelectedCountText.Text = $"已选择 {count + comboCount} 项";
        }

        private void CloseButton_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
        }

        private void CancelButton_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
        }

        private void ExecuteButton_Click(object sender, RoutedEventArgs e)
        {
            if (_loadFailed) return;

            var comboBoxSelections = new Dictionary<string, int>
            {
                ["browser"] = BrowserComboBox.SelectedIndex,
                ["wps"] = WpsComboBox.SelectedIndex,
                ["input_method"] = InputMethodComboBox.SelectedIndex,
                ["security"] = SecurityComboBox.SelectedIndex,
                ["activation"] = ActivationComboBox.SelectedIndex
            };

            var installDriver = DriverComboBox.SelectedIndex == 0;
            var migrateUsers = MigrateUsersCheckBox.IsChecked == true;

            var plan = _planBuilder.BuildFromCustomDeployment(
                _config!,
                CommonSoftware.Where(s => s.IsSelected).ToList(),
                MsApps.Where(s => s.IsSelected).ToList(),
                Scripts.Where(s => s.IsSelected).ToList(),
                _driverSupport,
                installDriver,
                comboBoxSelections,
                migrateUsers);

            if (plan.Software.Count == 0 && plan.MsApps?.Apps?.Count == 0 && plan.MigrateUsers?.Enabled != true)
            {
                MessageBox.Show("请至少选择一项要安装的软件", "提示", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            DialogResult = true;

            var userSelections = new Dictionary<string, string>();
            if (migrateUsers)
            {
                userSelections["migrate_users"] = "true";
            }
            _dialogService.ShowDeploymentProgress(plan, userSelections);
        }
    }
}
