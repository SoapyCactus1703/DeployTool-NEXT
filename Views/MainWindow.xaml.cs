using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using SmartDeployTool.Services;
using SmartDeployTool.ViewModels;

namespace SmartDeployTool.Views
{
    public partial class MainWindow : Window
    {
        private readonly ITouchInteractionService _touchInteractionService;
        private readonly ISettingsService _settingsService;
        private readonly MainViewModel _viewModel;

        public MainWindow(MainViewModel viewModel, ITouchInteractionService touchInteractionService, ISettingsService settingsService)
        {
            InitializeComponent();
            DataContext = viewModel;
            AllowsTransparency = true;
            WindowStyle = WindowStyle.None;
            ResizeMode = ResizeMode.CanResize;

            _touchInteractionService = touchInteractionService;
            _settingsService = settingsService;
            _viewModel = viewModel;

            StateChanged += MainWindow_StateChanged;
            Loaded += MainWindow_Loaded;

            viewModel.PropertyChanged += ViewModel_PropertyChanged;

            ApplyAdaptiveWindowSize();
            RestoreWindowSettings();
        }

        private void ViewModel_PropertyChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
        {
            if (e.PropertyName == nameof(MainViewModel.CurrentViewModel))
            {
                Dispatcher.BeginInvoke(() =>
                {
                    var animation = new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(200));
                    MainContentControl.BeginAnimation(UIElement.OpacityProperty, animation);
                });
            }
        }

        private void MainWindow_Loaded(object sender, RoutedEventArgs e)
        {
            _touchInteractionService.Initialize(PageContainer);
            _touchInteractionService.SwipeDetected += OnSwipeDetected;

            EnsureWindowFitsScreen();
        }

        private void ApplyAdaptiveWindowSize()
        {
            var screen = SystemParameters.PrimaryScreenWidth;
            var screenHeight = SystemParameters.PrimaryScreenHeight;

            var dpi = VisualTreeHelper.GetDpi(this);
            var physicalWidth = screen * dpi.DpiScaleX;
            var physicalHeight = screenHeight * dpi.DpiScaleY;

            double targetWidth, targetHeight, targetMinWidth, targetMinHeight;

            if (physicalWidth <= 1366)
            {
                targetWidth = 960;
                targetHeight = 560;
                targetMinWidth = 800;
                targetMinHeight = 480;
            }
            else if (physicalWidth <= 1920)
            {
                targetWidth = 1100;
                targetHeight = 650;
                targetMinWidth = 900;
                targetMinHeight = 550;
            }
            else
            {
                targetWidth = 1300;
                targetHeight = 750;
                targetMinWidth = 1000;
                targetMinHeight = 600;
            }

            Width = targetWidth;
            Height = targetHeight;
            MinWidth = targetMinWidth;
            MinHeight = targetMinHeight;

            WindowStartupLocation = WindowStartupLocation.CenterScreen;
        }

        private void EnsureWindowFitsScreen()
        {
            var workArea = SystemParameters.WorkArea;

            if (Width > workArea.Width * 0.9)
            {
                Width = workArea.Width * 0.9;
            }
            if (Height > workArea.Height * 0.9)
            {
                Height = workArea.Height * 0.9;
            }

            MinWidth = Math.Min(MinWidth, workArea.Width * 0.7);
            MinHeight = Math.Min(MinHeight, workArea.Height * 0.7);
        }

        private void OnSwipeDetected(object? sender, SwipeEventArgs e)
        {
            var navService = _viewModel.NavigationService;
            var currentIndex = _viewModel.SelectedNavIndex;
            var newIndex = e.Direction switch
            {
                SwipeDirection.Left => currentIndex + 1,
                SwipeDirection.Right => currentIndex - 1,
                _ => currentIndex
            };

            if (newIndex >= navService.MinNavIndex && newIndex <= navService.MaxNavIndex)
            {
                _viewModel.SelectedNavIndex = newIndex;
            }
        }

        private void MainWindow_StateChanged(object? sender, EventArgs e)
        {
            if (WindowState == WindowState.Maximized)
            {
                MainBorder.CornerRadius = new CornerRadius(0);
                MainBorder.Margin = new Thickness(7);
            }
            else
            {
                MainBorder.CornerRadius = new CornerRadius(12);
                MainBorder.Margin = new Thickness(0);
            }
        }

        private void TitleBarBorder_MouseDown(object sender, MouseButtonEventArgs e)
        {
            if (e.LeftButton == MouseButtonState.Pressed)
            {
                DragMove();
            }
        }

        private void MinimizeButton_Click(object sender, RoutedEventArgs e)
        {
            WindowState = WindowState.Minimized;
        }

        private void MaximizeButton_Click(object sender, RoutedEventArgs e)
        {
            ToggleMaximize();
        }

        private void ToggleMaximize()
        {
            if (WindowState == WindowState.Maximized)
            {
                WindowState = WindowState.Normal;
            }
            else
            {
                WindowState = WindowState.Maximized;
            }
        }

        private void CloseButton_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }

        protected override void OnClosed(EventArgs e)
        {
            SaveWindowSettings();
            _viewModel.PropertyChanged -= ViewModel_PropertyChanged;
            _touchInteractionService.SwipeDetected -= OnSwipeDetected;
            _touchInteractionService.Uninitialize();
            base.OnClosed(e);
        }

        private void RestoreWindowSettings()
        {
            var settings = _settingsService.Settings.Window;
            if (settings == null) return;

            if (!double.IsNaN(settings.Width) && !double.IsNaN(settings.Height))
            {
                Width = settings.Width;
                Height = settings.Height;
            }

            if (!double.IsNaN(settings.Left) && !double.IsNaN(settings.Top))
            {
                Left = settings.Left;
                Top = settings.Top;
            }

            if (settings.WindowState == (int)WindowState.Maximized)
            {
                WindowState = WindowState.Maximized;
            }
        }

        private void SaveWindowSettings()
        {
            var isMaximized = WindowState == WindowState.Maximized;
            var bounds = isMaximized ? RestoreBounds : new Rect(Left, Top, Width, Height);

            _settingsService.Settings.Window = new WindowSettings
            {
                Top = bounds.Top,
                Left = bounds.Left,
                Width = bounds.Width,
                Height = bounds.Height,
                WindowState = (int)WindowState
            };

            _settingsService.Save();
        }
    }
}
