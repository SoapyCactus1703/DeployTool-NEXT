using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media.Animation;
using SmartDeployTool.Services;
using SmartDeployTool.ViewModels;

namespace SmartDeployTool.Views
{
    public partial class MainWindow : Window
    {
        private readonly ITouchInteractionService _touchInteractionService;

        public MainWindow(MainViewModel viewModel, ITouchInteractionService touchInteractionService)
        {
            InitializeComponent();
            DataContext = viewModel;
            AllowsTransparency = true;
            WindowStyle = WindowStyle.None;
            ResizeMode = ResizeMode.CanResize;
            MinWidth = 900;
            MinHeight = 550;

            _touchInteractionService = touchInteractionService;

            StateChanged += MainWindow_StateChanged;
            Loaded += MainWindow_Loaded;

            viewModel.PropertyChanged += ViewModel_PropertyChanged;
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
        }

        private void OnSwipeDetected(object? sender, SwipeEventArgs e)
        {
            if (DataContext is MainViewModel viewModel)
            {
                var currentIndex = viewModel.SelectedNavIndex;
                var newIndex = e.Direction switch
                {
                    SwipeDirection.Left => currentIndex + 1,
                    SwipeDirection.Right => currentIndex - 1,
                    _ => currentIndex
                };

                if (newIndex >= 1 && newIndex <= 4)
                {
                    viewModel.SelectedNavIndex = newIndex;
                }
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
            _touchInteractionService.SwipeDetected -= OnSwipeDetected;
            _touchInteractionService.Uninitialize();
            base.OnClosed(e);
        }
    }
}
