using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Windows.Input;
using SmartDeployTool.Models;
using SmartDeployTool.Services;

namespace SmartDeployTool.ViewModels
{
    public class SingleItemViewModel : ViewModelBase
    {
        private readonly SingleItemConfig _item;
        private readonly IDialogService _dialogService;
        private readonly IDeploymentPlanBuilder _planBuilder;

        public string ItemName => _item.Name;
        public string ItemDescription => _item.Description;
        public string ItemIcon => _item.Icon;
        public string DialogTitleText => _item.Name;
        public string OptionsPrompt => _item.Optional?.Prompt ?? "请选择：";
        public bool IsOptionsPanelVisible => _item.Optional?.Options?.Count > 0;
        public ObservableCollection<SelectableOption> SelectableOptions { get; } = new();

        public ICommand ExecuteCommand { get; }
        public ICommand CancelCommand { get; }

        public event Action<bool>? CloseRequested;

        public SingleItemViewModel(SingleItemConfig item, IDialogService dialogService, IDeploymentPlanBuilder planBuilder)
        {
            _item = item;
            _dialogService = dialogService;
            _planBuilder = planBuilder;

            ExecuteCommand = new RelayCommand(Execute);
            CancelCommand = new RelayCommand(() => CloseRequested?.Invoke(false));

            InitializeOptions();
        }

        private void InitializeOptions()
        {
            if (_item.Optional?.Options == null) return;
            foreach (var option in _item.Optional.Options)
            {
                SelectableOptions.Add(new SelectableOption
                {
                    Name = option.Name,
                    Category = option.Category,
                    File = option.File,
                    IsSelected = false
                });
            }
        }

        private void Execute()
        {
            var plan = _planBuilder.BuildFromSingleItem(_item, new List<SelectableOption>(SelectableOptions));
            if (plan.Software == null || plan.Software.Count == 0)
            {
                _dialogService.ShowWarning("请至少选择一个选项", "提示");
                return;
            }
            _dialogService.ShowDeploymentProgress(plan, new Dictionary<string, string>());
            CloseRequested?.Invoke(true);
        }

        public void RequestClose(bool dialogResult = false)
        {
            CloseRequested?.Invoke(dialogResult);
        }
    }
}
