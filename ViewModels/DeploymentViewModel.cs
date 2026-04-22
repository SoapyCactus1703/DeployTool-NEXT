using System.Collections.ObjectModel;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;
using SmartDeployTool.Models;
using SmartDeployTool.Services;

namespace SmartDeployTool.ViewModels
{
    public class DeploymentViewModel : ViewModelBase
    {
        private readonly IDeploymentConfigService _configService;
        private readonly IDialogService _dialogService;
        private readonly IServerConnectionService _connectionService;
        private bool _isInitialized;

        public ObservableCollection<DeploymentCategoryGroup> Categories { get; }
        public ObservableCollection<SingleItemConfig> SingleItems { get; }

        public bool IsServerConnected => _connectionService.IsConnected;
        public string ConnectionStatus => _connectionService.StatusText;
        public string ConnectionStatusColor => _connectionService.StatusColor;

        private bool _hasCustomDeployment;
        public bool HasCustomDeployment
        {
            get => _hasCustomDeployment;
            set => SetProperty(ref _hasCustomDeployment, value);
        }

        public ICommand OpenFlowDialogCommand { get; }
        public ICommand OpenSingleDialogCommand { get; }
        public ICommand OpenCustomDeploymentCommand { get; }
        public ICommand RefreshConnectionCommand { get; }

        public DeploymentViewModel(
            IDeploymentConfigService configService,
            IDialogService dialogService,
            IServerConnectionService connectionService)
        {
            _configService = configService;
            _dialogService = dialogService;
            _connectionService = connectionService;

            Categories = new ObservableCollection<DeploymentCategoryGroup>();
            SingleItems = new ObservableCollection<SingleItemConfig>();

            _isInitialized = false;

            _connectionService.ConnectionStateChanged += OnConnectionStateChanged;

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

            RefreshConnectionCommand = new AsyncRelayCommand(RefreshConnectionStatusAsync);

            LoadDeploymentPlans();
            LoadSingleItems();
        }

        public override void Dispose()
        {
            _connectionService.ConnectionStateChanged -= OnConnectionStateChanged;
            base.Dispose();
        }

        private void OnConnectionStateChanged(object? sender, EventArgs e)
        {
            Application.Current?.Dispatcher.InvokeAsync(() =>
            {
                OnPropertyChanged(nameof(IsServerConnected));
                OnPropertyChanged(nameof(ConnectionStatus));
                OnPropertyChanged(nameof(ConnectionStatusColor));
            });
        }

        public async Task InitializeAsync()
        {
            if (_isInitialized) return;
            _isInitialized = true;

            await RefreshConnectionStatusAsync();
        }

        private void UpdateConnectionStatus()
        {
            HasCustomDeployment = _configService.HasCustomDeploymentConfig;
            OnPropertyChanged(nameof(IsServerConnected));
            OnPropertyChanged(nameof(ConnectionStatus));
            OnPropertyChanged(nameof(ConnectionStatusColor));
        }

        private async Task RefreshConnectionStatusAsync()
        {
            await _connectionService.RefreshAsync();
            await _configService.ReloadConfigsAsync();

            await Application.Current.Dispatcher.InvokeAsync(() =>
            {
                UpdateConnectionStatus();
                LoadDeploymentPlans();
                LoadSingleItems();
            });
        }

        private void LoadDeploymentPlans()
        {
            try
            {
                Categories.Clear();

                var categories = _configService.GetDeploymentCategories();

                foreach (var category in categories)
                {
                    var group = new DeploymentCategoryGroup
                    {
                        Name = category.DisplayName,
                        Plans = new ObservableCollection<DeploymentPlanInfo>()
                    };

                    foreach (var plan in category.Plans)
                    {
                        group.Plans.Add(plan);
                    }

                    Categories.Add(group);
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

        private void OpenFlowDialog(DeploymentPlanInfo planInfo)
        {
            var plan = _configService.LoadPlan(planInfo.Category, planInfo.FileName);
            if (plan == null)
            {
                _dialogService.ShowError($"无法加载部署方案: {planInfo.Name}", "错误");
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
            _dialogService.ShowCustomDeploymentDialog();
        }
    }
}
