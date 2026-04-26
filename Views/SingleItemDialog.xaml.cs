using System.Windows;
using System.Windows.Input;
using SmartDeployTool.ViewModels;

namespace SmartDeployTool.Views
{
    public partial class SingleItemDialog : Window
    {
        private readonly SingleItemViewModel _viewModel;

        public SingleItemDialog(SingleItemViewModel viewModel)
        {
            InitializeComponent();
            _viewModel = viewModel;
            DataContext = _viewModel;

            _viewModel.CloseRequested += (dialogResult) =>
            {
                DialogResult = dialogResult;
                Close();
            };

            KeyDown += (s, e) =>
            {
                if (e.Key == Key.Escape) _viewModel.RequestClose(false);
            };
        }
    }
}
