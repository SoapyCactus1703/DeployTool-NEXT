using System;
using System.Windows;

namespace SmartDeployTool.Services
{
    public enum SwipeDirection
    {
        Left,
        Right,
        Up,
        Down
    }

    public class SwipeEventArgs : EventArgs
    {
        public SwipeDirection Direction { get; init; }
        public double Velocity { get; init; }
        public FrameworkElement Source { get; init; } = null!;
    }

    public interface ITouchInteractionService
    {
        event EventHandler<SwipeEventArgs>? SwipeDetected;
        bool IsTouchDevice { get; }
        void Initialize(FrameworkElement element);
        void Uninitialize();
    }
}
