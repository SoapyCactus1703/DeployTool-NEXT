using System.Collections.ObjectModel;
using System.Threading.Tasks;
using System.Windows.Input;
using SmartDeployTool.Models;
using SmartDeployTool.Services;

namespace SmartDeployTool.ViewModels
{
    public class DeploymentViewModel : ViewModelBase
    {
        private readonly IDeploymentConfigService _configService;
        private readonly IDialogService _dialogService;
        private bool _isInitialized;
        private bool _isLoading;

        public ObservableCollection<DeploymentCategory> Categories { get; }
        public ObservableCollection<SingleItemConfig> SingleItems { get; }

        private bool _hasCustomDeployment;
        public bool HasCustomDeployment
        {
            get => _hasCustomDeployment;
            set => SetProperty(ref _hasCustomDeployment, value);
        }

        public bool IsLoading
        {
            get => _isLoading;
            set => SetProperty(ref _isLoading, value);
        }

        public ICommand OpenFlowDialogCommand { get; }
        public ICommand OpenSingleDialogCommand { get; }
        public ICommand OpenCustomDeploymentCommand { get; }

        public DeploymentViewModel(
            IDeploymentConfigService configService,
            IDialogService dialogService)
        {
            _configService = configService;
            _dialogService = dialogService;

            Categories = new ObservableCollection<DeploymentCategory>();
            SingleItems = new ObservableCollection<SingleItemConfig>();

            _isInitialized = false;

            OpenFlowDialogCommand = new RelayCommand(param =>
            {
                if (param is DeploymentPlanInfo plan)
                {
                    OpenFlowDialog(plan);
                }
            });

            OpenSingleDialogCommand = new RelayCommand(param =>
            {
                if (param is SingleItemConfig item)
                {
                    OpenSingleDialog(item);
                }
            });

            OpenCustomDeploymentCommand = new RelayCommand(param =>
            {
                OpenCustomDeploymentDialog();
            });

            LoadDeploymentPlans();
            LoadSingleItems();
        }

        public async Task InitializeAsync()
        {
            if (_isInitialized) return;
            _isInitialized = true;

            IsLoading = true;
            try
            {
                HasCustomDeployment = _configService.HasCustomDeploymentConfig;
            }
            finally
            {
                IsLoading = false;
            }
        }

        private void LoadDeploymentPlans()
        {
            try
            {
                Categories.Clear();

                var categories = _configService.GetDeploymentCategories();

                foreach (var category in categories)
                {
                    category.ObservablePlans = new ObservableCollection<DeploymentPlanInfo>(category.Plans);
                    Categories.Add(category);
                }
            }
            catch (System.Exception ex)
            {
                HandleException(ex);
            }
        }

        private void LoadSingleItems()
        {
            try
            {
                SingleItems.Clear();

                var items = _configService.GetSingleItems();

                foreach (var item in items)
                {
                    SingleItems.Add(item);
                }
            }
            catch (System.Exception ex)
            {
                HandleException(ex);
            }
        }

        private bool CheckNotAdapted(INotAdapted item)
        {
            if (!item.IsNotAdapted) return false;

            var message = item.NotAdaptedMessage;

            if (item.NotAdaptedAllowContinue)
            {
                return !_dialogService.ShowConfirm(message + "\n\n是否仍然继续？", "未适配提示");
            }

            _dialogService.ShowWarning(message, "未适配提示");
            return true;
        }

        private void OpenFlowDialog(DeploymentPlanInfo planInfo)
        {
            if (CheckNotAdapted(planInfo)) return;

            var plan = _configService.LoadPlan(planInfo.Category, planInfo.FileName);
            if (plan == null)
            {
                _dialogService.ShowError($"无法加载部署方案：{planInfo.Name}", "错误");
                return;
            }

            _dialogService.ShowFlowDeploymentDialog(plan);
        }

        private void OpenSingleDialog(SingleItemConfig item)
        {
            _dialogService.ShowSingleItemDialog(item);
        }

        private void OpenCustomDeploymentDialog()
        {
            var config = _configService.GetCustomDeploymentConfig();
            if (config != null && CheckNotAdapted(config)) return;

            _dialogService.ShowCustomDeploymentDialog();
        }
    }
}
