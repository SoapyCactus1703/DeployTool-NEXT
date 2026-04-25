using System.Windows;
using System.Windows.Input;
using SmartDeployTool.ViewModels;

namespace SmartDeployTool.Views
{
    public partial class FlowDeploymentDialog : Window
    {
        public FlowDeploymentViewModel ViewModel { get; }

        public FlowDeploymentDialog(FlowDeploymentViewModel viewModel)
        {
            InitializeComponent();
            ViewModel = viewModel;
            DataContext = ViewModel;

            DialogTitle.Text = ViewModel.PlanName;
            DialogSubtitle.Text = "选择部署选项";
            IconText.Text = ViewModel.IconLetter;
            FlowTitle.Text = ViewModel.PlanName;
            FlowDescription.Text = ViewModel.PlanDescription;
            FlowVersion.Text = ViewModel.PlanVersion;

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

        private void ViewDetailsButton_Click(object sender, RoutedEventArgs e)
        {
            ViewModel.ViewDetailsCommand.Execute(null);
        }

        private void ExecuteButton_Click(object sender, RoutedEventArgs e)
        {
            ViewModel.ExecuteCommand.Execute(null);
            if (ViewModel.DeploymentExecuted)
            {
                DialogResult = true;
            }
        }

        protected override void OnClosed(System.EventArgs e)
        {
            ViewModel.Dispose();
            base.OnClosed(e);
        }
    }
}
