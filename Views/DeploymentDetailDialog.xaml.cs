using System.Collections.Generic;
using System.Windows;
using System.Windows.Input;
using SmartDeployTool.Models;

namespace SmartDeployTool.Views
{
    public partial class DeploymentDetailDialog : Window
    {
        public DeploymentDetailDialog(string planName, List<SoftwareDisplayItem> items)
        {
            InitializeComponent();
            SummaryText.Text = $"共 {items.Count} 项安装任务";
            SoftwareList.ItemsSource = items;

            KeyDown += (s, e) =>
            {
                if (e.Key == Key.Escape) Close();
            };
        }

        private void CloseButton_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }
    }
}
