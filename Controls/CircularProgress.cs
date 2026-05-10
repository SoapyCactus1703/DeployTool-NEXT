using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using Shapes = System.Windows.Shapes;

namespace SmartDeployTool.Controls
{
    public class CircularProgress : Control
    {
        private static readonly CubicEase _cachedEasing = new() { EasingMode = EasingMode.EaseOut };
        private double _displayValue;
        private ArcSegment? _arcSegment;
        private PathFigure? _pathFigure;
        private PathGeometry? _pathGeometry;

        static CircularProgress()
        {
            DefaultStyleKeyProperty.OverrideMetadata(typeof(CircularProgress),
                new FrameworkPropertyMetadata(typeof(CircularProgress)));
        }

        public static readonly DependencyProperty ValueProperty =
            DependencyProperty.Register(nameof(Value), typeof(double), typeof(CircularProgress),
                new FrameworkPropertyMetadata(0.0, OnValueChanged));

        public static readonly DependencyProperty MaximumProperty =
            DependencyProperty.Register(nameof(Maximum), typeof(double), typeof(CircularProgress),
                new FrameworkPropertyMetadata(100.0, OnMaximumChanged));

        public static readonly DependencyProperty StrokeThicknessProperty =
            DependencyProperty.Register(nameof(StrokeThickness), typeof(double), typeof(CircularProgress),
                new FrameworkPropertyMetadata(8.0, OnStrokeThicknessChanged));

        public static readonly DependencyProperty ProgressColorProperty =
            DependencyProperty.Register(nameof(ProgressColor), typeof(Brush), typeof(CircularProgress),
                new FrameworkPropertyMetadata(GetDefaultAccentBrush()));

        public static readonly DependencyProperty TrackColorProperty =
            DependencyProperty.Register(nameof(TrackColor), typeof(Brush), typeof(CircularProgress),
                new FrameworkPropertyMetadata(GetDefaultTrackBrush()));

        public static readonly DependencyProperty TextProperty =
            DependencyProperty.Register(nameof(Text), typeof(string), typeof(CircularProgress),
                new FrameworkPropertyMetadata(string.Empty));

        private static readonly DependencyProperty DisplayValueProperty =
            DependencyProperty.Register("DisplayValue", typeof(double), typeof(CircularProgress),
                new FrameworkPropertyMetadata(0.0, OnDisplayValueChanged));

        private static SolidColorBrush GetDefaultAccentBrush()
        {
            var brush = Application.Current?.TryFindResource("AccentBrush") as SolidColorBrush;
            if (brush != null) return brush;
            var fallback = new SolidColorBrush(Color.FromRgb(0, 122, 255));
            fallback.Freeze();
            return fallback;
        }

        private static SolidColorBrush GetDefaultTrackBrush()
        {
            var brush = Application.Current?.TryFindResource("ProgressBarBackgroundBrush") as SolidColorBrush;
            if (brush != null) return brush;
            var fallback = new SolidColorBrush(Color.FromRgb(237, 239, 242));
            fallback.Freeze();
            return fallback;
        }

        public double Value
        {
            get => (double)GetValue(ValueProperty);
            set => SetValue(ValueProperty, value);
        }

        public double Maximum
        {
            get => (double)GetValue(MaximumProperty);
            set => SetValue(MaximumProperty, value);
        }

        public double StrokeThickness
        {
            get => (double)GetValue(StrokeThicknessProperty);
            set => SetValue(StrokeThicknessProperty, value);
        }

        public Brush ProgressColor
        {
            get => (Brush)GetValue(ProgressColorProperty);
            set => SetValue(ProgressColorProperty, value);
        }

        public Brush TrackColor
        {
            get => (Brush)GetValue(TrackColorProperty);
            set => SetValue(TrackColorProperty, value);
        }

        public string Text
        {
            get => (string)GetValue(TextProperty);
            set => SetValue(TextProperty, value);
        }

        private static void OnValueChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            var control = (CircularProgress)d;
            var fromValue = (double)control.GetValue(DisplayValueProperty);
            var toValue = Math.Max(0, Math.Min((double)e.NewValue, control.Maximum));

            if (Math.Abs(fromValue - toValue) < 0.01)
            {
                control.SetValue(DisplayValueProperty, toValue);
                return;
            }

            var animation = new DoubleAnimation
            {
                From = fromValue,
                To = toValue,
                Duration = TimeSpan.FromMilliseconds(300),
                EasingFunction = _cachedEasing
            };

            control.BeginAnimation(DisplayValueProperty, animation);
        }

        private static void OnDisplayValueChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            var control = (CircularProgress)d;
            control._displayValue = (double)e.NewValue;
            control.RenderArc(control._displayValue);
        }

        private static void OnMaximumChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            var control = (CircularProgress)d;
            control.RenderArc(control._displayValue);
        }

        private static void OnStrokeThicknessChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            var control = (CircularProgress)d;
            control.RenderArc(control._displayValue);
        }

        private void EnsureArcGeometry()
        {
            if (_arcSegment != null) return;

            _arcSegment = new ArcSegment
            {
                SweepDirection = SweepDirection.Clockwise,
                IsStroked = true
            };
            _pathFigure = new PathFigure
            {
                Segments = new PathSegmentCollection { _arcSegment }
            };
            _pathGeometry = new PathGeometry
            {
                Figures = new PathFigureCollection { _pathFigure }
            };
        }

        private void RenderArc(double currentValue)
        {
            if (GetTemplateChild("PART_Arc") is not Shapes.Path arc) return;

            var width = ActualWidth > 0 ? ActualWidth : Width;
            var height = ActualHeight > 0 ? ActualHeight : Height;

            if (width <= 0 || height <= 0)
            {
                arc.Data = Geometry.Empty;
                return;
            }

            var margin = StrokeThickness / 2;
            var centerX = width / 2;
            var centerY = height / 2;
            var radius = Math.Min(width, height) / 2 - margin;
            var angle = (currentValue / Maximum) * 360;

            if (angle >= 359.9)
            {
                var ellipse = new EllipseGeometry(new Point(centerX, centerY), radius, radius);
                ellipse.Freeze();
                arc.Data = ellipse;
            }
            else if (angle > 0)
            {
                EnsureArcGeometry();

                var startAngle = -90.0;
                var endAngle = startAngle + angle;
                var startPoint = GetPointOnCircle(centerX, centerY, radius, startAngle);
                var endPoint = GetPointOnCircle(centerX, centerY, radius, endAngle);
                var largeArc = angle > 180;

                if (_pathFigure == null || _arcSegment == null) return;

                _pathFigure.StartPoint = startPoint;
                _arcSegment.Point = endPoint;
                _arcSegment.Size = new Size(radius, radius);
                _arcSegment.IsLargeArc = largeArc;

                arc.Data = _pathGeometry;
            }
            else
            {
                arc.Data = Geometry.Empty;
            }
        }

        private Point GetPointOnCircle(double centerX, double centerY, double radius, double angleDegrees)
        {
            var angleRadians = angleDegrees * Math.PI / 180.0;
            return new Point(
                centerX + radius * Math.Cos(angleRadians),
                centerY + radius * Math.Sin(angleRadians));
        }

        protected override void OnRenderSizeChanged(SizeChangedInfo sizeInfo)
        {
            base.OnRenderSizeChanged(sizeInfo);
            RenderArc(_displayValue);
        }

        public override void OnApplyTemplate()
        {
            base.OnApplyTemplate();
            _displayValue = Value;
            BeginAnimation(DisplayValueProperty, null);
            SetValue(DisplayValueProperty, Value);
            RenderArc(_displayValue);
        }
    }
}
