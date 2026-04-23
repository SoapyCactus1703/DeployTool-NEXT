using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;

namespace SmartDeployTool.Controls
{
    public class NetworkChart : Control
    {
        private const int MaxPoints = 120;

        private readonly Queue<double> _downloadHistory = new();
        private readonly Queue<double> _uploadHistory = new();
        private double _peakSpeed = 1;

        private Path? _downloadFillPath;
        private Path? _uploadFillPath;
        private Path? _downloadPath;
        private Path? _uploadPath;

        private double _downloadSpeed;
        private double _uploadSpeed;

        static NetworkChart()
        {
            DefaultStyleKeyProperty.OverrideMetadata(typeof(NetworkChart),
                new FrameworkPropertyMetadata(typeof(NetworkChart)));
        }

        public static readonly DependencyProperty DownloadColorProperty =
            DependencyProperty.Register(nameof(DownloadColor), typeof(Brush), typeof(NetworkChart),
                new FrameworkPropertyMetadata(CreateFrozenBrush(59, 130, 246)));

        public static readonly DependencyProperty UploadColorProperty =
            DependencyProperty.Register(nameof(UploadColor), typeof(Brush), typeof(NetworkChart),
                new FrameworkPropertyMetadata(CreateFrozenBrush(16, 185, 129)));

        private static SolidColorBrush CreateFrozenBrush(byte r, byte g, byte b)
        {
            var brush = new SolidColorBrush(Color.FromRgb(r, g, b));
            brush.Freeze();
            return brush;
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

        public double DownloadSpeed
        {
            get => _downloadSpeed;
            set
            {
                _downloadSpeed = value;
                AddDataPoint(_downloadHistory, value);
                UpdatePeakSpeed(value);
                UpdateChart();
            }
        }

        public double UploadSpeed
        {
            get => _uploadSpeed;
            set
            {
                _uploadSpeed = value;
                AddDataPoint(_uploadHistory, value);
                UpdatePeakSpeed(value);
                UpdateChart();
            }
        }

        private void AddDataPoint(Queue<double> queue, double value)
        {
            queue.Enqueue(value);
            while (queue.Count > MaxPoints)
                queue.Dequeue();
        }

        private void UpdatePeakSpeed(double value)
        {
            var currentMax = Math.Max(_downloadSpeed, _uploadSpeed);
            _peakSpeed = Math.Max(_peakSpeed * 0.95, currentMax);
            _peakSpeed = Math.Max(_peakSpeed, 1);
        }

        public void PushData(double downloadSpeed, double uploadSpeed)
        {
            _downloadSpeed = downloadSpeed;
            _uploadSpeed = uploadSpeed;
            AddDataPoint(_downloadHistory, downloadSpeed);
            AddDataPoint(_uploadHistory, uploadSpeed);
            UpdatePeakSpeed(Math.Max(downloadSpeed, uploadSpeed));
            UpdateChart();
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

        private void UpdateChart()
        {
            if (_downloadFillPath == null || _uploadFillPath == null ||
                _downloadPath == null || _uploadPath == null) return;

            var width = ActualWidth > 0 ? ActualWidth : Width;
            var height = ActualHeight > 0 ? ActualHeight : Height;

            if (width <= 0 || height <= 0) return;

            var padding = 4;
            var chartWidth = width - padding * 2;
            var chartHeight = height - padding * 2;

            if (_downloadHistory.Count < 2)
            {
                _downloadFillPath.Data = Geometry.Empty;
                _uploadFillPath.Data = Geometry.Empty;
                _downloadPath.Data = Geometry.Empty;
                _uploadPath.Data = Geometry.Empty;
                return;
            }

            var downloadPoints = CreatePoints(_downloadHistory, chartWidth, chartHeight, padding);
            var uploadPoints = CreatePoints(_uploadHistory, chartWidth, chartHeight, padding);

            _downloadFillPath.Data = CreateFilledArea(downloadPoints, chartHeight, padding);
            _uploadFillPath.Data = CreateFilledArea(uploadPoints, chartHeight, padding);
            _downloadPath.Data = CreateLine(downloadPoints);
            _uploadPath.Data = CreateLine(uploadPoints);
        }

        private Point[] CreatePoints(Queue<double> data, double chartWidth, double chartHeight, double padding)
        {
            var points = new Point[data.Count];
            var i = 0;
            var xStep = chartWidth / (MaxPoints - 1);
            var startIndex = MaxPoints - data.Count;

            foreach (var value in data)
            {
                var x = padding + (startIndex + i) * xStep;
                var y = padding + chartHeight - (value / _peakSpeed) * chartHeight;
                points[i++] = new Point(x, y);
            }

            return points;
        }

        private Geometry CreateLine(Point[] points)
        {
            if (points.Length < 2) return Geometry.Empty;

            var geometry = new StreamGeometry();
            using (var context = geometry.Open())
            {
                context.BeginFigure(points[0], false, false);
                for (var i = 1; i < points.Length; i++)
                {
                    context.LineTo(points[i], true, false);
                }
            }
            geometry.Freeze();
            return geometry;
        }

        private Geometry CreateFilledArea(Point[] points, double chartHeight, double padding)
        {
            if (points.Length < 2) return Geometry.Empty;

            var geometry = new StreamGeometry();
            using (var context = geometry.Open())
            {
                context.BeginFigure(new Point(points[0].X, padding + chartHeight), true, true);
                context.LineTo(points[0], true, false);
                for (var i = 1; i < points.Length; i++)
                {
                    context.LineTo(points[i], true, false);
                }
                context.LineTo(new Point(points[^1].X, padding + chartHeight), true, false);
            }
            geometry.Freeze();
            return geometry;
        }

        protected override void OnRenderSizeChanged(SizeChangedInfo sizeInfo)
        {
            base.OnRenderSizeChanged(sizeInfo);
            UpdateChart();
        }

        public override void OnApplyTemplate()
        {
            base.OnApplyTemplate();
            _downloadFillPath = GetTemplateChild("PART_DownloadFill") as Path;
            _uploadFillPath = GetTemplateChild("PART_UploadFill") as Path;
            _downloadPath = GetTemplateChild("PART_DownloadPath") as Path;
            _uploadPath = GetTemplateChild("PART_UploadPath") as Path;

            if (_downloadFillPath != null)
                RenderOptions.SetCachingHint(_downloadFillPath, CachingHint.Cache);
            if (_uploadFillPath != null)
                RenderOptions.SetCachingHint(_uploadFillPath, CachingHint.Cache);
            if (_downloadPath != null)
                RenderOptions.SetCachingHint(_downloadPath, CachingHint.Cache);
            if (_uploadPath != null)
                RenderOptions.SetCachingHint(_uploadPath, CachingHint.Cache);

            UpdateChart();
        }
    }
}
