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
        public FrameworkElement Source { get; init; } = null!; // 在 init 阶段必须赋值
    }

    public interface ITouchInteractionService
    {
        event EventHandler<SwipeEventArgs>? SwipeDetected;
        bool IsTouchDevice { get; }
        void Initialize(FrameworkElement element);
        void Uninitialize();
    }
}
