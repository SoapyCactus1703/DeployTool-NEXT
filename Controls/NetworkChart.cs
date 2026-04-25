using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Shapes = System.Windows.Shapes;
using System.Windows.Threading;

namespace SmartDeployTool.Controls
{
    public class NetworkChart : Control
    {
        private const int MaxPoints = 120;
        private const double FillOpacity = 0.12;
        private readonly Queue<double> _downloadHistory = new();
        private readonly Queue<double> _uploadHistory = new();
        private double _peakSpeed = 1;
        private double[] _cachedArray = new double[MaxPoints];

        private Shapes.Path? _dlPath;
        private Shapes.Path? _ulPath;
        private Shapes.Path? _dlFill;
        private Shapes.Path? _ulFill;
        private Brush? _dlFillBrush;
        private Brush? _ulFillBrush;
        private bool _updatePending;

        static NetworkChart()
        {
            DefaultStyleKeyProperty.OverrideMetadata(typeof(NetworkChart),
                new FrameworkPropertyMetadata(typeof(NetworkChart)));
        }

        public static readonly DependencyProperty DownloadSpeedProperty =
            DependencyProperty.Register(nameof(DownloadSpeed), typeof(double), typeof(NetworkChart),
                new FrameworkPropertyMetadata(0.0, OnSpeedChanged));

        public static readonly DependencyProperty UploadSpeedProperty =
            DependencyProperty.Register(nameof(UploadSpeed), typeof(double), typeof(NetworkChart),
                new FrameworkPropertyMetadata(0.0, OnSpeedChanged));

        public static readonly DependencyProperty DownloadSpeedTextProperty =
            DependencyProperty.Register(nameof(DownloadSpeedText), typeof(string), typeof(NetworkChart),
                new FrameworkPropertyMetadata("0 B/s"));

        public static readonly DependencyProperty UploadSpeedTextProperty =
            DependencyProperty.Register(nameof(UploadSpeedText), typeof(string), typeof(NetworkChart),
                new FrameworkPropertyMetadata("0 B/s"));

        public static readonly DependencyProperty DownloadColorProperty =
            DependencyProperty.Register(nameof(DownloadColor), typeof(Brush), typeof(NetworkChart),
                new FrameworkPropertyMetadata(new SolidColorBrush(Color.FromRgb(16, 185, 129)), OnColorChanged));

        public static readonly DependencyProperty UploadColorProperty =
            DependencyProperty.Register(nameof(UploadColor), typeof(Brush), typeof(NetworkChart),
                new FrameworkPropertyMetadata(new SolidColorBrush(Color.FromRgb(59, 130, 246)), OnColorChanged));

        public double DownloadSpeed
        {
            get => (double)GetValue(DownloadSpeedProperty);
            set => SetValue(DownloadSpeedProperty, value);
        }

        public double UploadSpeed
        {
            get => (double)GetValue(UploadSpeedProperty);
            set => SetValue(UploadSpeedProperty, value);
        }

        public string DownloadSpeedText
        {
            get => (string)GetValue(DownloadSpeedTextProperty);
            set => SetValue(DownloadSpeedTextProperty, value);
        }

        public string UploadSpeedText
        {
            get => (string)GetValue(UploadSpeedTextProperty);
            set => SetValue(UploadSpeedTextProperty, value);
        }

        public Brush DownloadColor
        {
            get => (Brush)GetValue(DownloadColorProperty);
            set => SetValue(DownloadColorProperty, value);
        }

        public Brush UploadColor
        {
            get => (Brush)GetValue(UploadColorProperty);
            set => SetValue(UploadColorProperty, value);
        }

        private static void OnSpeedChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            var chart = (NetworkChart)d;
            if (chart._updatePending) return;

            chart._updatePending = true;
            chart.Dispatcher.BeginInvoke(() =>
            {
                chart._updatePending = false;
                chart.AddDataPoint();
                chart.UpdateChart();
            }, DispatcherPriority.Render);
        }

        private static void OnColorChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            var chart = (NetworkChart)d;
            chart.UpdateFillBrushes();
        }

        private void UpdateFillBrushes()
        {
            _dlFillBrush = CreateFillBrush(DownloadColor);
            _ulFillBrush = CreateFillBrush(UploadColor);

            if (_dlFill != null) _dlFill.Fill = _dlFillBrush;
            if (_ulFill != null) _ulFill.Fill = _ulFillBrush;
        }

        private static Brush CreateFillBrush(Brush source)
        {
            if (source is SolidColorBrush scb)
            {
                var c = scb.Color;
                var fillBrush = new SolidColorBrush(
                    Color.FromArgb((byte)(c.A * FillOpacity), c.R, c.G, c.B));
                fillBrush.Freeze();
                return fillBrush;
            }
            var clone = source.CloneCurrentValue();
            clone.Opacity = FillOpacity;
            clone.Freeze();
            return clone;
        }

        private void AddDataPoint()
        {
            var dl = Math.Max(0, DownloadSpeed);
            var ul = Math.Max(0, UploadSpeed);

            _downloadHistory.Enqueue(dl);
            _uploadHistory.Enqueue(ul);

            while (_downloadHistory.Count > MaxPoints)
                _downloadHistory.Dequeue();
            while (_uploadHistory.Count > MaxPoints)
                _uploadHistory.Dequeue();

            var currentMax = Math.Max(dl, ul);
            _peakSpeed = Math.Max(_peakSpeed * 0.95, currentMax);
            _peakSpeed = Math.Max(_peakSpeed, 1);

            DownloadSpeedText = Helpers.FormatHelper.FormatNetworkSpeed((float)dl);
            UploadSpeedText = Helpers.FormatHelper.FormatNetworkSpeed((float)ul);
        }

        private void UpdateChart()
        {
            if (_dlPath == null || _ulPath == null || _dlFill == null || _ulFill == null) return;

            var width = ActualWidth > 0 ? ActualWidth : Width;
            var height = ActualHeight > 0 ? ActualHeight : Height;

            if (width <= 0 || height <= 0) return;

            var dlGeometry = CreateCurveGeometry(_downloadHistory, width, height, out var dlFigure);
            var ulGeometry = CreateCurveGeometry(_uploadHistory, width, height, out var ulFigure);

            dlGeometry.Freeze();
            ulGeometry.Freeze();

            _dlPath.Data = dlGeometry;
            _ulPath.Data = ulGeometry;

            var dlFillGeometry = CreateFillGeometry(dlFigure, width, height);
            var ulFillGeometry = CreateFillGeometry(ulFigure, width, height);

            dlFillGeometry.Freeze();
            ulFillGeometry.Freeze();

            _dlFill.Data = dlFillGeometry;
            _ulFill.Data = ulFillGeometry;
        }

        private PathGeometry CreateCurveGeometry(Queue<double> data, double width, double height, out PathFigure figure)
        {
            var count = 0;
            foreach (var d in data)
            {
                if (count < _cachedArray.Length)
                    _cachedArray[count++] = d;
            }

            var points = new List<Point>(count);
            var stepX = width / (MaxPoints - 1);
            var startX = width - (count - 1) * stepX;

            for (int i = 0; i < count; i++)
            {
                var x = startX + i * stepX;
                var y = height - (_cachedArray[i] / _peakSpeed) * (height * 0.9) - height * 0.05;
                y = Math.Max(height * 0.02, Math.Min(height * 0.98, y));
                points.Add(new Point(x, y));
            }

            if (points.Count < 2)
            {
                figure = new PathFigure();
                return new PathGeometry();
            }

            var segments = new PathSegmentCollection(points.Count - 1);
            for (int i = 1; i < points.Count; i++)
            {
                var prev = points[i - 1];
                var curr = points[i];
                var midX = (prev.X + curr.X) / 2;

                segments.Add(new BezierSegment(
                    new Point(midX, prev.Y),
                    new Point(midX, curr.Y),
                    curr,
                    true));
            }

            figure = new PathFigure(points[0], segments, false);
            return new PathGeometry(new[] { figure });
        }

        private PathGeometry CreateFillGeometry(PathFigure curveFigure, double width, double height)
        {
            if (curveFigure.Segments.Count == 0)
                return new PathGeometry();

            var fillSegments = new PathSegmentCollection(curveFigure.Segments.Count + 2);
            foreach (var seg in curveFigure.Segments)
                fillSegments.Add(seg);

            fillSegments.Add(new LineSegment(new Point(width, height), true));
            fillSegments.Add(new LineSegment(new Point(curveFigure.StartPoint.X, height), true));

            var fillFigure = new PathFigure(curveFigure.StartPoint, fillSegments, true);
            return new PathGeometry(new[] { fillFigure });
        }

        public void PushData(double downloadSpeed, double uploadSpeed)
        {
            DownloadSpeed = downloadSpeed;
            UploadSpeed = uploadSpeed;
        }

        public void LoadHistory(double[] downloads, double[] uploads, double peakSpeed)
        {
            _downloadHistory.Clear();
            _uploadHistory.Clear();

            if (downloads != null)
            {
                foreach (var d in downloads)
                    _downloadHistory.Enqueue(d);
            }
            if (uploads != null)
            {
                foreach (var u in uploads)
                    _uploadHistory.Enqueue(u);
            }

            _peakSpeed = Math.Max(peakSpeed, 1);
            UpdateChart();
        }

        protected override void OnRenderSizeChanged(SizeChangedInfo sizeInfo)
        {
            base.OnRenderSizeChanged(sizeInfo);
            UpdateChart();
        }

        public override void OnApplyTemplate()
        {
            base.OnApplyTemplate();

            _dlPath = GetTemplateChild("PART_DownloadPath") as Shapes.Path;
            _ulPath = GetTemplateChild("PART_UploadPath") as Shapes.Path;
            _dlFill = GetTemplateChild("PART_DownloadFill") as Shapes.Path;
            _ulFill = GetTemplateChild("PART_UploadFill") as Shapes.Path;

            UpdateFillBrushes();
            UpdateChart();
        }
    }
}
