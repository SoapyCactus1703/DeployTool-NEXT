using System.Windows;
using System.Windows.Controls;

namespace SmartDeployTool.Controls
{
    public class LoadingOverlay : ContentControl
    {
        static LoadingOverlay()
        {
            DefaultStyleKeyProperty.OverrideMetadata(typeof(LoadingOverlay),
                new FrameworkPropertyMetadata(typeof(LoadingOverlay)));
        }

        public static readonly DependencyProperty IsLoadingProperty =
            DependencyProperty.Register(nameof(IsLoading), typeof(bool), typeof(LoadingOverlay),
                new PropertyMetadata(false));

        public static readonly DependencyProperty LoadingTextProperty =
            DependencyProperty.Register(nameof(LoadingText), typeof(string), typeof(LoadingOverlay),
                new PropertyMetadata("正在加载..."));

        public static readonly DependencyProperty ProgressProperty =
            DependencyProperty.Register(nameof(Progress), typeof(double), typeof(LoadingOverlay),
                new PropertyMetadata(0.0));

        public static readonly DependencyProperty ShowProgressProperty =
            DependencyProperty.Register(nameof(ShowProgress), typeof(bool), typeof(LoadingOverlay),
                new PropertyMetadata(false));

        public bool IsLoading
        {
            get => (bool)GetValue(IsLoadingProperty);
            set => SetValue(IsLoadingProperty, value);
        }

        public string LoadingText
        {
            get => (string)GetValue(LoadingTextProperty);
            set => SetValue(LoadingTextProperty, value);
        }

        public double Progress
        {
            get => (double)GetValue(ProgressProperty);
            set => SetValue(ProgressProperty, value);
        }

        public bool ShowProgress
        {
            get => (bool)GetValue(ShowProgressProperty);
            set => SetValue(ShowProgressProperty, value);
        }
    }
}
