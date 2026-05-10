using System;
using System.Globalization;
using System.Windows;
using System.Windows.Data;

namespace SmartDeployTool.Converters
{
    public class IndexToBoolConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is int index && parameter is string param)
            {
                if (int.TryParse(param, out int targetIndex))
                {
                    return index == targetIndex;
                }
            }
            return false;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is bool isSelected && isSelected && parameter is string param)
            {
                if (int.TryParse(param, out int targetIndex))
                {
                    return targetIndex;
                }
            }
            return 0;
        }
    }

    public class IndexToVisibilityConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is int index && parameter is string param && int.TryParse(param, out int target))
                return index == target ? Visibility.Visible : Visibility.Collapsed;
            return Visibility.Collapsed;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            return Binding.DoNothing;
        }
    }
}
