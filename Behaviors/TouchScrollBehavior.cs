using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;

namespace SmartDeployTool.Behaviors
{
    public static class TouchScrollBehavior
    {
        private const double DragThreshold = 5.0;
        private const double InertiaDeceleration = 0.95;
        private const double InertiaThreshold = 0.5;
        private const int InertiaIntervalMs = 16;

        public static readonly DependencyProperty IsEnabledProperty =
            DependencyProperty.RegisterAttached(
                "IsEnabled",
                typeof(bool),
                typeof(TouchScrollBehavior),
                new PropertyMetadata(false, OnIsEnabledChanged));

        public static bool GetIsEnabled(DependencyObject obj) => (bool)obj.GetValue(IsEnabledProperty);
        public static void SetIsEnabled(DependencyObject obj, bool value) => obj.SetValue(IsEnabledProperty, value);

        private static readonly DependencyProperty ScrollStateProperty =
            DependencyProperty.RegisterAttached(
                "ScrollState",
                typeof(ScrollState),
                typeof(TouchScrollBehavior),
                new PropertyMetadata(null));

        private static ScrollState? GetScrollState(DependencyObject obj) => (ScrollState?)obj.GetValue(ScrollStateProperty);
        private static void SetScrollState(DependencyObject obj, ScrollState? value) => obj.SetValue(ScrollStateProperty, value);

        private static void OnIsEnabledChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is not ScrollViewer sv) return;

            if ((bool)e.NewValue)
            {
                var state = new ScrollState(sv);
                SetScrollState(sv, state);
                sv.PreviewMouseDown += OnPreviewMouseDown;
                sv.PreviewMouseMove += OnPreviewMouseMove;
                sv.PreviewMouseUp += OnPreviewMouseUp;
            }
            else
            {
                sv.PreviewMouseDown -= OnPreviewMouseDown;
                sv.PreviewMouseMove -= OnPreviewMouseMove;
                sv.PreviewMouseUp -= OnPreviewMouseUp;
                SetScrollState(sv, null);
            }
        }

        private static void OnPreviewMouseDown(object sender, MouseButtonEventArgs e)
        {
            if (e.ChangedButton != MouseButton.Left) return;
            var sv = (ScrollViewer)sender;
            var state = GetScrollState(sv);
            if (state == null) return;

            state.StopInertia();
            state.StartPoint = e.GetPosition(sv);
            state.StartTime = DateTime.Now;
            state.StartVerticalOffset = sv.VerticalOffset;
            state.StartHorizontalOffset = sv.HorizontalOffset;
            state.IsDragging = false;
            state.IsTracking = true;
            state.LastPoint = state.StartPoint;
            state.LastTime = state.StartTime;
            state.LastVelocityY = 0;
        }

        private static void OnPreviewMouseMove(object sender, MouseEventArgs e)
        {
            var sv = (ScrollViewer)sender;
            var state = GetScrollState(sv);
            if (state == null || !state.IsTracking) return;

            var currentPoint = e.GetPosition(sv);
            var delta = state.StartPoint - currentPoint;

            if (!state.IsDragging)
            {
                if (Math.Abs(delta.Y) < DragThreshold && Math.Abs(delta.X) < DragThreshold)
                    return;

                state.IsDragging = true;
            }

            e.Handled = true;

            var newVertical = state.StartVerticalOffset + delta.Y;
            newVertical = Math.Max(0, Math.Min(sv.ScrollableHeight, newVertical));
            sv.ScrollToVerticalOffset(newVertical);

            var newHorizontal = state.StartHorizontalOffset + delta.X;
            newHorizontal = Math.Max(0, Math.Min(sv.ScrollableWidth, newHorizontal));
            sv.ScrollToHorizontalOffset(newHorizontal);

            var now = DateTime.Now;
            var elapsed = (now - state.LastTime).TotalMilliseconds;
            if (elapsed > 0)
            {
                var deltaY = state.LastPoint.Y - currentPoint.Y;
                state.LastVelocityY = deltaY / elapsed;
            }
            state.LastPoint = currentPoint;
            state.LastTime = now;
        }

        private static void OnPreviewMouseUp(object sender, MouseButtonEventArgs e)
        {
            var sv = (ScrollViewer)sender;
            var state = GetScrollState(sv);
            if (state == null || !state.IsTracking) return;

            state.IsTracking = false;

            if (state.IsDragging)
            {
                e.Handled = true;
                state.StartInertia();
            }
        }

        private class ScrollState
        {
            public ScrollViewer ScrollViewer { get; }
            public Point StartPoint { get; set; }
            public DateTime StartTime { get; set; }
            public double StartVerticalOffset { get; set; }
            public double StartHorizontalOffset { get; set; }
            public bool IsDragging { get; set; }
            public bool IsTracking { get; set; }
            public Point LastPoint { get; set; }
            public DateTime LastTime { get; set; }
            public double LastVelocityY { get; set; }

            private DispatcherTimer? _inertiaTimer;
            private double _inertiaVelocityY;

            public ScrollState(ScrollViewer sv)
            {
                ScrollViewer = sv;
            }

            public void StartInertia()
            {
                _inertiaVelocityY = LastVelocityY * 16;

                if (Math.Abs(_inertiaVelocityY) < InertiaThreshold)
                    return;

                _inertiaTimer = new DispatcherTimer
                {
                    Interval = TimeSpan.FromMilliseconds(InertiaIntervalMs)
                };
                _inertiaTimer.Tick += OnInertiaTick;
                _inertiaTimer.Start();
            }

            public void StopInertia()
            {
                if (_inertiaTimer != null)
                {
                    _inertiaTimer.Stop();
                    _inertiaTimer.Tick -= OnInertiaTick;
                    _inertiaTimer = null;
                }
            }

            private void OnInertiaTick(object? sender, EventArgs e)
            {
                _inertiaVelocityY *= InertiaDeceleration;

                if (Math.Abs(_inertiaVelocityY) < InertiaThreshold)
                {
                    StopInertia();
                    return;
                }

                var newOffset = ScrollViewer.VerticalOffset + _inertiaVelocityY;
                newOffset = Math.Max(0, Math.Min(ScrollViewer.ScrollableHeight, newOffset));
                ScrollViewer.ScrollToVerticalOffset(newOffset);
            }
        }
    }
}
