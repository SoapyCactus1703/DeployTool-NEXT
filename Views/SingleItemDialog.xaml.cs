using System.Collections.Generic;
using System.Windows;
using System.Windows.Input;
using SmartDeployTool.Models;
using SmartDeployTool.Services;

namespace SmartDeployTool.Views
{
    public partial class SingleItemDialog : Window
    {
        private readonly IDialogService _dialogService;
        private readonly IDeploymentPlanBuilder _planBuilder;
        private readonly SingleItemConfig _item;
        private readonly List<SelectableOption> _selectableOptions = new();

        public SingleItemDialog(SingleItemConfig item, IDialogService dialogService, IDeploymentPlanBuilder planBuilder)
        {
            InitializeComponent();
            _dialogService = dialogService;
            _planBuilder = planBuilder;
            _item = item;

            InitializeUI();

            KeyDown += (s, e) =>
            {
                if (e.Key == Key.Escape) DialogResult = false;
            };
        }

        private void InitializeUI()
        {
            DialogTitle.Text = _item.Name;
            DialogSubtitle.Text = "确认执行此操作";
            IconText.Text = _item.Icon;
            ItemTitle.Text = _item.Name;
            ItemDescription.Text = _item.Description;

            if (_item.Optional != null && _item.Optional.Options != null && _item.Optional.Options.Count > 0)
            {
                OptionsPanel.Visibility = Visibility.Visible;
                OptionsPrompt.Text = _item.Optional.Prompt;

                _selectableOptions.Clear();
                foreach (var option in _item.Optional.Options)
                {
                    _selectableOptions.Add(new SelectableOption
                    {
                        Name = option.Name,
                        Category = option.Category,
                        File = option.File,
                        IsSelected = false
                    });
                }

                OptionsItemsControl.ItemsSource = _selectableOptions;
            }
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
            var plan = _planBuilder.BuildFromSingleItem(_item, _selectableOptions);

            if (plan.Software == null || plan.Software.Count == 0)
            {
                _dialogService.ShowWarning("请至少选择一个选项", "提示");
                return;
            }

            _dialogService.ShowDeploymentProgress(plan, new Dictionary<string, string>());
            DialogResult = true;
            Close();
        }
    }
}
