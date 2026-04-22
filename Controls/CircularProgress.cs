using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;

namespace SmartDeployTool.Controls
{
    public class CircularProgress : Control
    {
        private double _animatedValue;
        private System.Windows.Threading.DispatcherTimer? _animationTimer;

        static CircularProgress()
        {
            DefaultStyleKeyProperty.OverrideMetadata(typeof(CircularProgress),
                new FrameworkPropertyMetadata(typeof(CircularProgress)));
        }

        public static readonly DependencyProperty ValueProperty =
            DependencyProperty.Register(nameof(Value), typeof(double), typeof(CircularProgress),
                new FrameworkPropertyMetadata(0.0, FrameworkPropertyMetadataOptions.AffectsRender, OnValueChanged));

        public static readonly DependencyProperty MaximumProperty =
            DependencyProperty.Register(nameof(Maximum), typeof(double), typeof(CircularProgress),
                new FrameworkPropertyMetadata(100.0, FrameworkPropertyMetadataOptions.AffectsRender));

        public static readonly DependencyProperty StrokeThicknessProperty =
            DependencyProperty.Register(nameof(StrokeThickness), typeof(double), typeof(CircularProgress),
                new FrameworkPropertyMetadata(8.0, FrameworkPropertyMetadataOptions.AffectsRender));

        public static readonly DependencyProperty ProgressColorProperty =
            DependencyProperty.Register(nameof(ProgressColor), typeof(Brush), typeof(CircularProgress),
                new FrameworkPropertyMetadata(new SolidColorBrush(Color.FromRgb(0, 122, 255))));

        public static readonly DependencyProperty TrackColorProperty =
            DependencyProperty.Register(nameof(TrackColor), typeof(Brush), typeof(CircularProgress),
                new FrameworkPropertyMetadata(new SolidColorBrush(Color.FromRgb(237, 239, 242))));

        public static readonly DependencyProperty TextProperty =
            DependencyProperty.Register(nameof(Text), typeof(string), typeof(CircularProgress),
                new FrameworkPropertyMetadata(string.Empty));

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
            var control = d as CircularProgress;
            control?.StartAnimation();
        }

        private void StartAnimation()
        {
            if (_animationTimer == null)
            {
                _animationTimer = new System.Windows.Threading.DispatcherTimer
                {
                    Interval = System.TimeSpan.FromMilliseconds(16)
                };
                _animationTimer.Tick += AnimationTimer_Tick;
            }

            if (!_animationTimer.IsEnabled)
            {
                _animationTimer.Start();
            }
        }

        private void AnimationTimer_Tick(object? sender, System.EventArgs e)
        {
            var target = Value;
            var diff = target - _animatedValue;

            if (System.Math.Abs(diff) < 0.3)
            {
                _animatedValue = target;
                _animationTimer?.Stop();
            }
            else
            {
                _animatedValue += diff * 0.2;
            }

            RenderArc(_animatedValue);
        }

        private void RenderArc(double currentValue)
        {
            if (GetTemplateChild("PART_Arc") is Path arc)
            {
                var width = ActualWidth > 0 ? ActualWidth : Width;
                var height = ActualHeight > 0 ? ActualHeight : Height;

                if (width <= 0 || height <= 0)
                {
                    arc.Data = Geometry.Empty;
                    return;
                }

                var halfStroke = StrokeThickness / 2;
                var centerX = width / 2;
                var centerY = height / 2;
                var radius = Math.Min(width, height) / 2 - halfStroke - halfStroke;

                var angle = (currentValue / Maximum) * 360;

                if (angle >= 359.9)
                {
                    arc.Data = new EllipseGeometry(new Point(centerX, centerY), radius, radius);
                }
                else if (angle > 0)
                {
                    var startAngle = -90.0;
                    var endAngle = startAngle + angle;

                    var startPoint = GetPointOnCircle(centerX, centerY, radius, startAngle);
                    var endPoint = GetPointOnCircle(centerX, centerY, radius, endAngle);

                    var largeArc = angle > 180;

                    var segments = new PathSegmentCollection
                    {
                        new ArcSegment(endPoint, new Size(radius, radius), 0, largeArc, SweepDirection.Clockwise, true)
                    };

                    var figure = new PathFigure(startPoint, segments, false);
                    arc.Data = new PathGeometry(new[] { figure });
                }
                else
                {
                    arc.Data = Geometry.Empty;
                }
            }
        }

        private void UpdateProgress()
        {
            RenderArc(_animatedValue);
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
            UpdateProgress();
        }

        public override void OnApplyTemplate()
        {
            base.OnApplyTemplate();
            _animatedValue = Value;
            UpdateProgress();
        }
    }
}
