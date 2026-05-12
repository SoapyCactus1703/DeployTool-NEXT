using System.Windows.Input;
using SmartDeployTool.Constants;
using SmartDeployTool.Services;

namespace SmartDeployTool.ViewModels
{
    public class MainViewModel : ViewModelBase
    {
        private readonly INavigationService _navigationService;
        private readonly ILogService _logService;
        private readonly IDialogService _dialogService;
        private readonly IThemeService _themeService;

        private bool _isHamburgerMenuOpen;
        private bool _isDarkMode;

        public ViewModelBase CurrentViewModel => _navigationService.CurrentViewModel;

        public INavigationService NavigationService => _navigationService;

        public int SelectedNavIndex
        {
            get => _navigationService.SelectedNavIndex;
            set
            {
                if (value != _navigationService.SelectedNavIndex)
                {
                    _navigationService.NavigateTo(value);
                    OnPropertyChanged();
                }
            }
        }

        public bool IsHamburgerMenuOpen
        {
            get => _isHamburgerMenuOpen;
            set => SetProperty(ref _isHamburgerMenuOpen, value);
        }

        public bool IsDarkMode
        {
            get => _isDarkMode;
            set => SetProperty(ref _isDarkMode, value);
        }

        public bool IsDialogOpen => _dialogService.IsDialogOpen;

        public InitializationViewModel Initialization { get; }

        public string AppTitle => AppVersion.Title;

        public ICommand ToggleHamburgerMenuCommand { get; }
        public ICommand ToggleThemeCommand { get; }
        public ICommand OpenSettingsCommand { get; }
        public ICommand OpenUpdateCommand { get; }
        public ICommand SelectNavCommand { get; }

        public MainViewModel(
            INavigationService navigationService,
            ILogService logService,
            IDialogService dialogService,
            IThemeService themeService,
            InitializationViewModel initializationViewModel)
        {
            _navigationService = navigationService;
            _logService = logService;
            _dialogService = dialogService;
            _themeService = themeService;
            Initialization = initializationViewModel;

            _isDarkMode = themeService.IsDarkMode;

            ToggleHamburgerMenuCommand = new RelayCommand(_ => IsHamburgerMenuOpen = !IsHamburgerMenuOpen);
            ToggleThemeCommand = new RelayCommand(_ => _themeService.ToggleTheme());
            OpenSettingsCommand = new RelayCommand(_ => OpenSettingsWindow());
            OpenUpdateCommand = new RelayCommand(_ => OpenUpdateWindow());
            SelectNavCommand = new RelayCommand(param =>
            {
                if (param is string indexStr && int.TryParse(indexStr, out int index))
                {
                    SelectedNavIndex = index;
                }
            });

            _navigationService.CurrentViewModelChanged += vm => OnPropertyChanged(nameof(CurrentViewModel));
            _navigationService.SelectedNavIndexChanged += idx => OnPropertyChanged(nameof(SelectedNavIndex));

            _themeService.ThemeChanged += isDark => IsDarkMode = isDark;
            _dialogService.DialogStateChanged += () => OnPropertyChanged(nameof(IsDialogOpen));

            _logService.LogInfo("应用程序启动");
        }

        private void OpenSettingsWindow()
        {
            IsHamburgerMenuOpen = false;
            _logService.LogInfo("打开设置窗口");
            _dialogService.ShowSettingsWindow();
        }

        private void OpenUpdateWindow()
        {
            IsHamburgerMenuOpen = false;
            _logService.LogInfo("打开更新窗口");
            _dialogService.ShowUpdateWindow();
        }

        public override void Dispose()
        {
            Initialization.Dispose();
            base.Dispose();
        }
    }
}
