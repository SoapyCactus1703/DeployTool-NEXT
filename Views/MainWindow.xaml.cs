using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using SmartDeployTool.ViewModels;

namespace SmartDeployTool.Views
{
    public partial class MainWindow : Window
    {
        public MainWindow(MainViewModel viewModel)
        {
            InitializeComponent();
            DataContext = viewModel;
            AllowsTransparency = true;
            WindowStyle = WindowStyle.None;
            ResizeMode = ResizeMode.CanResize;
            MinWidth = 900;
            MinHeight = 550;

            // 监听窗口状态变化，调整圆角
            StateChanged += MainWindow_StateChanged;
        }

        private void MainWindow_StateChanged(object? sender, EventArgs e)
        {
            if (WindowState == WindowState.Maximized)
            {
                // 最大化时移除圆角
                MainBorder.CornerRadius = new CornerRadius(0);
                // 添加边距以避开任务栏边缘
                MainBorder.Margin = new Thickness(7);
            }
            else
            {
                // 正常状态恢复圆角
                MainBorder.CornerRadius = new CornerRadius(12);
                MainBorder.Margin = new Thickness(0);
            }
        }

        // 标题栏双击最大化
        private void TitleBar_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (e.ClickCount == 2)
            {
                ToggleMaximize();
            }
        }

        // 窗口拖动 - 在标题栏 Border 上处理
        private void TitleBarBorder_MouseDown(object sender, MouseButtonEventArgs e)
        {
            if (e.LeftButton == MouseButtonState.Pressed)
            {
                DragMove();
            }
        }

        // 窗口控制按钮事件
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
    }
}
