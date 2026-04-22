using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using SmartDeployTool.Models;
using SmartDeployTool.Services;

namespace SmartDeployTool.Views
{
    public partial class FlowDeploymentDialog : Window
    {
        private readonly IDeploymentConfigService _configService;
        private readonly IDialogService _dialogService;
        private readonly DeploymentPlan _plan;
        private readonly ICpuDetectionService _cpuDetectionService;

        public Dictionary<string, string> UserSelections { get; } = new();

        public FlowDeploymentDialog(IDeploymentConfigService configService, DeploymentPlan plan, ICpuDetectionService cpuDetectionService, IDialogService dialogService)
        {
            InitializeComponent();
            _configService = configService;
            _dialogService = dialogService;
            _plan = plan;
            _cpuDetectionService = cpuDetectionService;

            InitializeUI();
        }

        private void InitializeUI()
        {
            DialogTitle.Text = _plan.Name;
            DialogSubtitle.Text = "选择部署选项";
            IconText.Text = _plan.Name.Length > 0 ? _plan.Name[0].ToString() : "?";
            FlowTitle.Text = _plan.Name;
            FlowDescription.Text = _plan.Description;
            FlowVersion.Text = $"版本: {_plan.Version}";

            StepsOverview.ItemsSource = GetStepsOverview();
            BuildOptionsPanel();
        }

        private List<string> GetStepsOverview()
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

            return steps.Where(s => s.condition).Select(s => s.label).ToList();
        }

        private void BuildOptionsPanel()
        {
            OptionsPanel.Children.Clear();

            if (_plan.MigrateUsers?.Enabled == true)
            {
                AddMigrateUsersOption();
            }

            AddOptionGroup("browser", _plan.Optional?.Browser);
            AddOptionGroup("wps", _plan.Optional?.Wps);
            AddOptionGroup("input_method", _plan.Optional?.InputMethod);

            if (_plan.Optional?.Driver != null)
            {
                AddDriverOptionGroup();
            }

            AddOptionGroup("security", _plan.FinalSteps?.Security);

            if (OptionsPanel.Children.Count == 0)
            {
                var noOptionsText = new TextBlock
                {
                    Text = "此部署方案无需选择选项",
                    FontSize = 13,
                    Foreground = Application.Current.FindResource("SecondaryTextBrush") as System.Windows.Media.Brush,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center,
                    Margin = new Thickness(0, 20, 0, 0)
                };
                OptionsPanel.Children.Add(noOptionsText);
            }
        }

        private void AddOptionGroup(string key, OptionalItemBase? optionalItem)
        {
            if (optionalItem == null) return;
            AddOptionGroup(key, optionalItem.Prompt, optionalItem.Options);
        }

        private void AddOptionGroup(string key, string prompt, List<OptionalOption> options)
        {
            var border = new Border
            {
                Background = Application.Current.FindResource("CardBackgroundBrush") as System.Windows.Media.Brush,
                CornerRadius = new CornerRadius(8),
                Padding = new Thickness(12),
                Margin = new Thickness(0, 0, 0, 8)
            };

            var stackPanel = new StackPanel();

            var promptText = new TextBlock
            {
                Text = prompt,
                FontSize = 13,
                FontWeight = FontWeights.SemiBold,
                Foreground = Application.Current.FindResource("PrimaryTextBrush") as System.Windows.Media.Brush,
                Margin = new Thickness(0, 0, 0, 8)
            };
            stackPanel.Children.Add(promptText);

            var comboBox = new ComboBox
            {
                Width = double.NaN,
                HorizontalAlignment = HorizontalAlignment.Stretch,
                FontSize = 13,
                Padding = new Thickness(12, 8, 12, 8),
                Height = 36,
                Style = Application.Current.FindResource("ModernComboBoxStyle") as Style
            };

            foreach (var option in options)
            {
                comboBox.Items.Add(option.Name);
            }

            if (comboBox.Items.Count > 0)
            {
                comboBox.SelectedIndex = 0;
            }

            comboBox.SelectionChanged += (s, e) =>
            {
                if (comboBox.SelectedItem is string selected)
                {
                    UserSelections[key] = selected;
                }
            };

            if (comboBox.Items.Count > 0)
            {
                UserSelections[key] = (string)comboBox.Items[0];
            }

            stackPanel.Children.Add(comboBox);

            border.Child = stackPanel;
            OptionsPanel.Children.Add(border);
        }

        private void AddMigrateUsersOption()
        {
            var border = new Border
            {
                Background = Application.Current.FindResource("CardBackgroundBrush") as System.Windows.Media.Brush,
                CornerRadius = new CornerRadius(8),
                Padding = new Thickness(12),
                Margin = new Thickness(0, 0, 0, 8)
            };

            var stackPanel = new StackPanel();

            var promptText = new TextBlock
            {
                Text = _plan.MigrateUsers?.Prompt ?? "是否迁移用户文件夹至D盘？",
                FontSize = 13,
                FontWeight = FontWeights.SemiBold,
                Foreground = Application.Current.FindResource("PrimaryTextBrush") as System.Windows.Media.Brush,
                Margin = new Thickness(0, 0, 0, 4)
            };
            stackPanel.Children.Add(promptText);

            var descText = new TextBlock
            {
                Text = "将新用户配置文件路径重定向至D:\\Users，需确保D盘存在",
                FontSize = 11,
                Foreground = Application.Current.FindResource("SecondaryTextBrush") as System.Windows.Media.Brush,
                Margin = new Thickness(0, 0, 0, 8),
                TextWrapping = TextWrapping.Wrap
            };
            stackPanel.Children.Add(descText);

            var checkBox = new CheckBox
            {
                Content = "启用迁移",
                FontSize = 13,
                IsChecked = false,
                Foreground = Application.Current.FindResource("PrimaryTextBrush") as System.Windows.Media.Brush
            };

            checkBox.Checked += (s, e) => UserSelections["migrate_users"] = "true";
            checkBox.Unchecked += (s, e) => UserSelections["migrate_users"] = "false";

            UserSelections["migrate_users"] = "false";

            stackPanel.Children.Add(checkBox);

            border.Child = stackPanel;
            OptionsPanel.Children.Add(border);
        }

        private void AddDriverOptionGroup()
        {
            IntelDriverSupport driverSupport;
            try
            {
                driverSupport = _cpuDetectionService.CheckIntelDriverSupport();
            }
            catch (Exception ex)
            {
                driverSupport = new IntelDriverSupport { StatusMessage = $"检测失败: {ex.Message}" };
            }

            var border = new Border
            {
                Background = Application.Current.FindResource("CardBackgroundBrush") as System.Windows.Media.Brush,
                CornerRadius = new CornerRadius(8),
                Padding = new Thickness(12),
                Margin = new Thickness(0, 0, 0, 8)
            };

            var stackPanel = new StackPanel();

            var promptText = new TextBlock
            {
                Text = _plan.Optional?.Driver?.Prompt ?? "显卡驱动",
                FontSize = 13,
                FontWeight = FontWeights.SemiBold,
                Foreground = Application.Current.FindResource("PrimaryTextBrush") as System.Windows.Media.Brush ?? new System.Windows.Media.SolidColorBrush(System.Windows.Media.Colors.Black),
                Margin = new Thickness(0, 0, 0, 4)
            };
            stackPanel.Children.Add(promptText);

            var cpuInfoText = new TextBlock
            {
                Text = driverSupport.StatusMessage,
                FontSize = 11,
                Foreground = Application.Current.FindResource("SecondaryTextBrush") as System.Windows.Media.Brush,
                Margin = new Thickness(0, 0, 0, 8)
            };
            stackPanel.Children.Add(cpuInfoText);

            var comboBox = new ComboBox
            {
                Width = double.NaN,
                HorizontalAlignment = HorizontalAlignment.Stretch,
                FontSize = 13,
                Padding = new Thickness(12, 8, 12, 8),
                Height = 36,
                Style = Application.Current.FindResource("ModernComboBoxStyle") as Style
            };

            if (driverSupport.CanInstall)
            {
                comboBox.Items.Add("安装驱动");
                comboBox.Items.Add("不安装驱动");
                comboBox.SelectedIndex = 0;
                UserSelections["driver"] = driverSupport.RecommendedDriver == "6-12"
                    ? "Intel显卡驱动 (6-12代)"
                    : "Intel显卡驱动 (3-5代)";
            }
            else
            {
                comboBox.Items.Add("不支持");
                comboBox.SelectedIndex = 0;
                comboBox.IsEnabled = false;
                UserSelections["driver"] = "不安装驱动";
            }

            comboBox.SelectionChanged += (s, e) =>
            {
                if (comboBox.SelectedItem is string selected)
                {
                    UserSelections["driver"] = selected == "安装驱动"
                        ? (driverSupport.RecommendedDriver == "6-12" ? "Intel显卡驱动 (6-12代)" : "Intel显卡驱动 (3-5代)")
                        : "不安装驱动";
                }
            };

            stackPanel.Children.Add(comboBox);

            border.Child = stackPanel;
            OptionsPanel.Children.Add(border);
        }

        private void CloseButton_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
        }

        private void CancelButton_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
        }

        private void ViewDetailsButton_Click(object sender, RoutedEventArgs e)
        {
            var items = GetSoftwareDisplayItems();
            _dialogService.ShowDeploymentDetailDialog(_plan.Name, items);
        }

        private List<SoftwareDisplayItem> GetSoftwareDisplayItems()
        {
            var items = new List<SoftwareDisplayItem>();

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

            var finalStepEntries = new (object? item, Func<object, SoftwareDisplayItem>? factory)[]
            {
                (_plan.FinalSteps?.Activation as object, o => new SoftwareDisplayItem { Order = ((ActivationItem)o).Order, Name = ((ActivationItem)o).Name, Category = "系统激活", Status = "必装" }),
                (_plan.FinalSteps?.Dotnet as object, o => new SoftwareDisplayItem { Order = ((DotnetItem)o).Order, Name = ((DotnetItem)o).Name, Category = "运行时", Status = "必装" }),
            };

            foreach (var entry in finalStepEntries)
            {
                if (entry.item != null && entry.factory != null)
                {
                    items.Add(entry.factory(entry.item));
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

            return items.OrderBy(i => i.Order).ToList();
        }

        private void ExecuteButton_Click(object sender, RoutedEventArgs e)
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

            DialogResult = true;

            _dialogService.ShowDeploymentProgress(_plan, UserSelections);
        }
    }
}
