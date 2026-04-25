using System.Windows;
using System.Windows.Input;
using SmartDeployTool.ViewModels;

namespace SmartDeployTool.Views
{
    public partial class CustomDeploymentDialog : Window
    {
        public CustomDeploymentViewModel ViewModel { get; }

        public CustomDeploymentDialog(CustomDeploymentViewModel viewModel)
        {
            InitializeComponent();
            ViewModel = viewModel;
            DataContext = ViewModel;

            if (ViewModel.LoadFailed)
            {
                Loaded += (_, _) => Controls.CustomDialogWindow.ShowError("自定义部署配置文件不存在或格式错误", "错误");
                return;
            }

            KeyDown += (s, e) =>
            {
                if (e.Key == Key.Escape) DialogResult = false;
            };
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
            ViewModel.ExecuteCommand.Execute(null);
        }

        protected override void OnClosed(System.EventArgs e)
        {
            ViewModel.Dispose();
            base.OnClosed(e);
        }
    }
}
