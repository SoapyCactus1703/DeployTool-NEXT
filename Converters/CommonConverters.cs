using System;
using System.Globalization;
using System.Windows;
using System.Windows.Data;
using System.Windows.Media;
using SmartDeployTool.Helpers;

namespace SmartDeployTool.Converters
{
    internal static class ThemeBrushes
    {
        private static SolidColorBrush CreateFallback(byte r, byte g, byte b)
        {
            var brush = new SolidColorBrush(Color.FromRgb(r, g, b));
            brush.Freeze();
            return brush;
        }

        public static Brush Green =>
            Application.Current?.TryFindResource("SuccessBrush") as SolidColorBrush
            ?? CreateFallback(0x22, 0xC5, 0x5E);

        public static Brush Red =>
            Application.Current?.TryFindResource("ErrorBrush") as SolidColorBrush
            ?? CreateFallback(0xEF, 0x44, 0x44);

        public static Brush Blue =>
            Application.Current?.TryFindResource("AccentBrush") as SolidColorBrush
            ?? CreateFallback(0x00, 0x7A, 0xFF);

        public static Brush Orange =>
            Application.Current?.TryFindResource("WarningBrush") as SolidColorBrush
            ?? CreateFallback(0xF5, 0x9E, 0x0B);

        public static Brush Gray =>
            Application.Current?.TryFindResource("DisabledBrush") as SolidColorBrush
            ?? CreateFallback(0x80, 0x80, 0x80);
    }

    public class InverseBooleanToVisibilityConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is bool boolValue)
            {
                return boolValue ? Visibility.Collapsed : Visibility.Visible;
            }
            return Visibility.Visible;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is Visibility visibility)
            {
                return visibility != Visibility.Visible;
            }
            return false;
        }
    }

    public class NullToVisibilityConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is string str)
                return string.IsNullOrEmpty(str) ? Visibility.Collapsed : Visibility.Visible;
            return value == null ? Visibility.Collapsed : Visibility.Visible;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            return Binding.DoNothing;
        }
    }

    public class NonZeroToVisibilityConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is int i) return i != 0 ? Visibility.Visible : Visibility.Collapsed;
            if (value is double d) return d != 0 ? Visibility.Visible : Visibility.Collapsed;
            if (value is float f) return f != 0 ? Visibility.Visible : Visibility.Collapsed;
            return Visibility.Collapsed;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            return Binding.DoNothing;
        }
    }

    public class NetworkSpeedConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is float bytesPerSecond)
            {
                return FormatHelper.FormatNetworkSpeed(bytesPerSecond);
            }
            return "0 B/s";
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            return Binding.DoNothing;
        }
    }

    public class BoolToColorConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is bool boolValue && boolValue)
            {
                return ThemeBrushes.Green;
            }
            return ThemeBrushes.Red;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            return Binding.DoNothing;
        }
    }

    public class RectConverter : IMultiValueConverter
    {
        public object Convert(object[] values, Type targetType, object parameter, CultureInfo culture)
        {
            if (values.Length == 2 && values[0] is double width && values[1] is double height)
            {
                return new Rect(0, 0, width, height);
            }
            return new Rect(0, 0, 0, 0);
        }

        public object[] ConvertBack(object value, Type[] targetTypes, object parameter, CultureInfo culture)
        {
            return Array.Empty<object>();
        }
    }

    public class BoolToAccentBgConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is true)
                return ThemeBrushes.Blue;
            return Brushes.Transparent;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            return Binding.DoNothing;
        }
    }

    public class BoolToAccentFgConverter : IValueConverter
    {
        private static readonly SolidColorBrush FallbackSecondaryBrush;

        static BoolToAccentFgConverter()
        {
            FallbackSecondaryBrush = new SolidColorBrush(Color.FromRgb(0x6B, 0x72, 0x80));
            FallbackSecondaryBrush.Freeze();
        }

        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is true)
                return Brushes.White;
            return Application.Current?.TryFindResource("SecondaryTextBrush") as Brush
                   ?? FallbackSecondaryBrush;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            return Binding.DoNothing;
        }
    }
}
