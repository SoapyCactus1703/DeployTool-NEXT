using System.Collections.Specialized;
using System.Windows;
using System.Windows.Input;
using SmartDeployTool.ViewModels;

namespace SmartDeployTool.Views
{
    public partial class DeploymentProgressWindow : Window
    {
        public DeploymentProgressViewModel ViewModel { get; }

        public DeploymentProgressWindow(DeploymentProgressViewModel viewModel)
        {
            InitializeComponent();
            ViewModel = viewModel;
            DataContext = ViewModel;

            ViewModel.PropertyChanged += ViewModel_PropertyChanged;
            ViewModel.Logs.CollectionChanged += Logs_CollectionChanged;

            KeyDown += (s, e) =>
            {
                if (e.Key == Key.Escape)
                {
                    if (ViewModel.IsCancelButtonVisible)
                        ViewModel.CancelCommand.Execute(null);
                }
            };

            Loaded += DeploymentProgressWindow_Loaded;
        }

        private void ViewModel_PropertyChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
        {
            if (e.PropertyName == nameof(DeploymentProgressViewModel.IsCompleted))
            {
                if (ViewModel.IsCompleted)
                {
                    Activate();
                }
            }
        }

        private void Logs_CollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
        {
            if (e.Action == NotifyCollectionChangedAction.Add)
            {
                Dispatcher.BeginInvoke(() =>
                {
                    if (LogItemsControl.Items.Count > 0)
                    {
                        LogItemsControl.ScrollIntoView(LogItemsControl.Items[LogItemsControl.Items.Count - 1]);
                    }
                });
            }
        }

        private async void DeploymentProgressWindow_Loaded(object sender, RoutedEventArgs e)
        {
            try
            {
                await ViewModel.ExecuteDeploymentAsync();
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"部署执行异常: {ex.Message}");
            }
        }

        private void CloseButton_Click(object sender, RoutedEventArgs e)
        {
            if (!ViewModel.IsCompleted)
            {
                if (ViewModel.IsCancelButtonVisible)
                    ViewModel.CancelCommand.Execute(null);
                return;
            }
            Close();
        }

        private void ConfirmButton_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }
        protected override void OnClosed(System.EventArgs e)
        {
            ViewModel.PropertyChanged -= ViewModel_PropertyChanged;
            ViewModel.Logs.CollectionChanged -= Logs_CollectionChanged;
            ViewModel.Dispose();
            base.OnClosed(e);
        }
    }
}
