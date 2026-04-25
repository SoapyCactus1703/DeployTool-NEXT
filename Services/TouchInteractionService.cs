using System;
using System.Windows;
using System.Windows.Input;

namespace SmartDeployTool.Services
{
    public class TouchInteractionService : ITouchInteractionService
    {
        private const double MinSwipeDistance = 50;
        private const double MinSwipeVelocity = 0.5;

        private FrameworkElement? _element;
        private Point _mouseDownPosition;
        private DateTime _mouseDownTime;
        private bool _isMouseDown;

        public event EventHandler<SwipeEventArgs>? SwipeDetected;

        public bool IsTouchDevice => TouchDetectionService.IsTouchDevice();

        public void Initialize(FrameworkElement element)
        {
            if (_element != null)
            {
                Uninitialize();
            }

            _element = element;
            _element.PreviewMouseDown += OnPreviewMouseDown;
            _element.PreviewMouseUp += OnPreviewMouseUp;
        }

        public void Uninitialize()
        {
            if (_element == null) return;

            _element.PreviewMouseDown -= OnPreviewMouseDown;
            _element.PreviewMouseUp -= OnPreviewMouseUp;
            _element = null;
        }

        private void OnPreviewMouseDown(object sender, MouseButtonEventArgs e)
        {
            if (e.ChangedButton != MouseButton.Left) return;

            _isMouseDown = true;
            _mouseDownPosition = e.GetPosition(_element);
            _mouseDownTime = DateTime.Now;
        }

        private void OnPreviewMouseUp(object sender, MouseButtonEventArgs e)
        {
            if (!_isMouseDown || e.ChangedButton != MouseButton.Left) return;

            _isMouseDown = false;

            var upPosition = e.GetPosition(_element);
            var deltaX = upPosition.X - _mouseDownPosition.X;
            var deltaY = upPosition.Y - _mouseDownPosition.Y;

            var absDeltaX = Math.Abs(deltaX);
            var absDeltaY = Math.Abs(deltaY);

            if (absDeltaX < MinSwipeDistance && absDeltaY < MinSwipeDistance)
                return;

            if (absDeltaY > absDeltaX)
                return;

            var elapsed = (DateTime.Now - _mouseDownTime).TotalMilliseconds;
            if (elapsed <= 0) elapsed = 1;

            var velocity = absDeltaX / elapsed;

            if (velocity < MinSwipeVelocity && absDeltaX < MinSwipeDistance * 2)
                return;

            var direction = deltaX > 0 ? SwipeDirection.Right : SwipeDirection.Left;

            SwipeDetected?.Invoke(this, new SwipeEventArgs
            {
                Direction = direction,
                Velocity = velocity,
                Source = _element!
            });
        }
    }
}
