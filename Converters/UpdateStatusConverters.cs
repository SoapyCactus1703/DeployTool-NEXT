using System;
using System.Globalization;
using System.Windows;
using System.Windows.Data;
using System.Windows.Media;
using SmartDeployTool.ViewModels;

namespace SmartDeployTool.Converters
{
    public class UpdateStatusToBrushConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is UpdateViewModel.UpdateStatusType status)
            {
                return status switch
                {
                    UpdateViewModel.UpdateStatusType.Checking => Application.Current?.TryFindResource("AccentBrush") ?? Brushes.Blue,
                    UpdateViewModel.UpdateStatusType.UpToDate => Application.Current?.TryFindResource("SuccessBrush") ?? Brushes.Green,
                    UpdateViewModel.UpdateStatusType.UpdateAvailable => Application.Current?.TryFindResource("ErrorBrush") ?? Brushes.Red,
                    UpdateViewModel.UpdateStatusType.Downloading => Application.Current?.TryFindResource("AccentBrush") ?? Brushes.Blue,
                    UpdateViewModel.UpdateStatusType.ReadyToInstall => Application.Current?.TryFindResource("SuccessBrush") ?? Brushes.Green,
                    UpdateViewModel.UpdateStatusType.Error => Application.Current?.TryFindResource("ErrorBrush") ?? Brushes.Red,
                    _ => Brushes.Gray
                };
            }
            return Brushes.Gray;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            return Binding.DoNothing;
        }
    }
}
