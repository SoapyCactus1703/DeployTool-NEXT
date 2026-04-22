using System.Windows.Controls;
using SmartDeployTool.Controls;
using SmartDeployTool.ViewModels;

namespace SmartDeployTool.Views
{
    public partial class SystemOverviewPage : UserControl
    {
        private NetworkChart? _networkChart;
        private SystemOverviewViewModel? _currentVm;

        public SystemOverviewPage()
        {
            InitializeComponent();
            Loaded += OnLoaded;
            DataContextChanged += OnDataContextChanged;
            Unloaded += OnUnloaded;
        }

        private void OnLoaded(object sender, System.Windows.RoutedEventArgs e)
        {
            _networkChart = NetworkChartControl;
        }

        private void OnDataContextChanged(object sender, System.Windows.DependencyPropertyChangedEventArgs e)
        {
            if (e.OldValue is SystemOverviewViewModel oldVm)
            {
                oldVm.DataUpdated -= OnDataUpdated;
            }
            if (e.NewValue is SystemOverviewViewModel newVm)
            {
                _currentVm = newVm;
                newVm.DataUpdated += OnDataUpdated;
            }
        }

        private void OnUnloaded(object sender, System.Windows.RoutedEventArgs e)
        {
            if (_currentVm != null)
            {
                _currentVm.DataUpdated -= OnDataUpdated;
                _currentVm = null;
            }
        }

        private void OnDataUpdated(float totalDownload, float totalUpload)
        {
            _networkChart?.PushData(totalDownload, totalUpload);
        }
    }
}
