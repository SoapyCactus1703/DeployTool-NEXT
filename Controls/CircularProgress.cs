using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;

namespace SmartDeployTool.Controls
{
    public class CircularProgress : Control
    {
        private Path? _arcPath;
        private double _currentValue;
        private bool _isAnimating;
        private DateTime _lastAnimationTime;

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
                new FrameworkPropertyMetadata(100.0, OnValueChanged));

        public static readonly DependencyProperty StrokeThicknessProperty =
            DependencyProperty.Register(nameof(StrokeThickness), typeof(double), typeof(CircularProgress),
                new FrameworkPropertyMetadata(8.0, OnValueChanged));

        public static readonly DependencyProperty ProgressColorProperty =
            DependencyProperty.Register(nameof(ProgressColor), typeof(Brush), typeof(CircularProgress),
                new FrameworkPropertyMetadata(CreateFrozenBrush(0, 122, 255)));

        public static readonly DependencyProperty TrackColorProperty =
            DependencyProperty.Register(nameof(TrackColor), typeof(Brush), typeof(CircularProgress),
                new FrameworkPropertyMetadata(CreateFrozenBrush(237, 239, 242)));

        public static readonly DependencyProperty TextProperty =
            DependencyProperty.Register(nameof(Text), typeof(string), typeof(CircularProgress),
                new FrameworkPropertyMetadata(string.Empty));

        private static SolidColorBrush CreateFrozenBrush(byte r, byte g, byte b)
        {
            var brush = new SolidColorBrush(Color.FromRgb(r, g, b));
            brush.Freeze();
            return brush;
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
            control.StartAnimation();
        }

        private void StartAnimation()
        {
            if (_isAnimating) return;

            _isAnimating = true;
            _lastAnimationTime = DateTime.Now;
            CompositionTarget.Rendering += OnRendering;
        }

        private void OnRendering(object? sender, EventArgs e)
        {
            var now = DateTime.Now;
            var elapsed = (now - _lastAnimationTime).TotalMilliseconds;

            if (elapsed < 16) return;

            _lastAnimationTime = now;

            var target = Value;
            var diff = target - _currentValue;

            if (Math.Abs(diff) < 0.5)
            {
                _currentValue = target;
                _isAnimating = false;
                CompositionTarget.Rendering -= OnRendering;
            }
            else
            {
                _currentValue += diff * 0.15;
            }

            UpdateArc(_currentValue);
        }

        private void UpdateArc(double currentValue)
        {
            if (_arcPath == null) return;

            var width = ActualWidth > 0 ? ActualWidth : Width;
            var height = ActualHeight > 0 ? ActualHeight : Height;

            if (width <= 0 || height <= 0)
            {
                _arcPath.Data = Geometry.Empty;
                return;
            }

            var margin = StrokeThickness / 2;
            var centerX = width / 2;
            var centerY = height / 2;
            var radius = Math.Min(width, height) / 2 - margin;

            var angle = (currentValue / Maximum) * 360;

            StreamGeometry geometry;
            if (angle >= 359.9)
            {
                geometry = new StreamGeometry();
                using (var context = geometry.Open())
                {
                    context.BeginFigure(new Point(centerX + radius, centerY), false, false);
                    context.ArcTo(new Point(centerX - radius, centerY), new Size(radius, radius), 180, false, SweepDirection.Clockwise, true, false);
                    context.ArcTo(new Point(centerX + radius, centerY), new Size(radius, radius), 180, false, SweepDirection.Clockwise, true, false);
                }
            }
            else if (angle > 0)
            {
                var startAngle = -90.0;
                var endAngle = startAngle + angle;

                var startPoint = GetPointOnCircle(centerX, centerY, radius, startAngle);
                var endPoint = GetPointOnCircle(centerX, centerY, radius, endAngle);
                var largeArc = angle > 180;

                geometry = new StreamGeometry();
                using (var context = geometry.Open())
                {
                    context.BeginFigure(startPoint, false, false);
                    context.ArcTo(endPoint, new Size(radius, radius), 0, largeArc, SweepDirection.Clockwise, true, false);
                }
            }
            else
            {
                _arcPath.Data = Geometry.Empty;
                return;
            }

            geometry.Freeze();
            _arcPath.Data = geometry;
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
            UpdateArc(_currentValue);
        }

        public override void OnApplyTemplate()
        {
            base.OnApplyTemplate();
            _arcPath = GetTemplateChild("PART_Arc") as Path;
            _currentValue = Value;
            UpdateArc(_currentValue);
        }
    }
}
