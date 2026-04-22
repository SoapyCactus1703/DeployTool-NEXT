using System.Windows.Controls;
using System.Windows.Input;

namespace SmartDeployTool.Views
{
    public partial class DriverInstallPage : UserControl
    {
        public DriverInstallPage()
        {
            InitializeComponent();
        }

        private void ConnectionStatus_Click(object sender, MouseButtonEventArgs e)
        {
            var viewModel = DataContext as ViewModels.DriverInstallViewModel;
            viewModel?.RefreshConnectionCommand.Execute(null);
        }
    }
}
