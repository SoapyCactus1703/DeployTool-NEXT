using System;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Threading;

namespace SmartDeployTool.Services
{
    public interface IDispatcherService
    {
        Task InvokeAsync(Action action);
        Task InvokeAsync(Action action, DispatcherPriority priority);
        Task<T> InvokeAsync<T>(Func<T> func);
        void BeginInvoke(Action action);
        bool CheckAccess();
    }

    public class WpfDispatcherService : IDispatcherService
    {
        public Task InvokeAsync(Action action)
        {
            return Application.Current.Dispatcher.InvokeAsync(action).Task;
        }

        public Task InvokeAsync(Action action, DispatcherPriority priority)
        {
            return Application.Current.Dispatcher.InvokeAsync(action, priority).Task;
        }

        public Task<T> InvokeAsync<T>(Func<T> func)
        {
            return Application.Current.Dispatcher.InvokeAsync(func).Task;
        }

        public void BeginInvoke(Action action)
        {
            Application.Current.Dispatcher.BeginInvoke(action);
        }

        public bool CheckAccess()
        {
            return Application.Current.Dispatcher.CheckAccess();
        }
    }
}
