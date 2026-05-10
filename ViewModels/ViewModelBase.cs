using System;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using System.Windows.Input;

namespace SmartDeployTool.ViewModels
{
    public class ViewModelBase : INotifyPropertyChanged, IDisposable
    {
        public event PropertyChangedEventHandler? PropertyChanged;

        private static Action<Exception>? _globalExceptionHandler;

        public static void SetGlobalExceptionHandler(Action<Exception> handler)
        {
            _globalExceptionHandler = handler;
        }

        protected virtual void OnPropertyChanged([CallerMemberName] string? propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }

        protected bool SetProperty<T>(ref T field, T value, [CallerMemberName] string? propertyName = null)
        {
            if (EqualityComparer<T>.Default.Equals(field, value)) return false;
            field = value;
            OnPropertyChanged(propertyName);
            return true;
        }

        internal static void HandleException(Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[ViewModel] 未处理异常: {ex}");
            _globalExceptionHandler?.Invoke(ex);
        }

        protected static async Task RunOperationAsync(Func<Task> operation, Action<Exception>? onError = null)
        {
            try
            {
                await operation().ConfigureAwait(false);
            }
            catch (OperationCanceledException) { }
            catch (Exception ex)
            {
                if (onError != null)
                    onError(ex);
                else
                    HandleException(ex);
            }
        }

        public virtual void OnActivated() { }
        public virtual void OnDeactivated() { }

        public virtual void Dispose() { }
    }

    public class RelayCommand : ICommand
    {
        private readonly Action<object?> _execute;
        private readonly Func<object?, bool>? _canExecute;
        private event EventHandler? _canExecuteChanged;

        public RelayCommand(Action<object?> execute, Func<object?, bool>? canExecute = null)
        {
            _execute = execute ?? throw new ArgumentNullException(nameof(execute));
            _canExecute = canExecute;
        }

        public RelayCommand(Action execute, Func<bool>? canExecute = null)
            : this(_ => execute(), canExecute != null ? _ => canExecute() : null)
        {
        }

        public bool CanExecute(object? parameter)
        {
            return _canExecute == null || _canExecute(parameter);
        }

        public void Execute(object? parameter)
        {
            _execute(parameter);
        }

        public void RaiseCanExecuteChanged()
        {
            _canExecuteChanged?.Invoke(this, EventArgs.Empty);
        }

        public event EventHandler? CanExecuteChanged
        {
            add => _canExecuteChanged += value;
            remove => _canExecuteChanged -= value;
        }
    }

    public abstract class AsyncRelayCommandBase : ICommand
    {
        private volatile bool _isExecuting;
        private event EventHandler? _canExecuteChanged;

        public bool IsExecuting => _isExecuting;

        protected void SetExecuting(bool value)
        {
            if (_isExecuting != value)
            {
                _isExecuting = value;
                RaiseCanExecuteChanged();
            }
        }

        protected abstract bool CanExecuteCore();
        protected abstract Task ExecuteCoreAsync();

        public bool CanExecute(object? parameter)
        {
            return !IsExecuting && CanExecuteCore();
        }

        public async void Execute(object? parameter)
        {
            if (!CanExecute(parameter)) return;

            SetExecuting(true);
            try
            {
                await ExecuteCoreAsync();
            }
            catch (OperationCanceledException)
            {
                System.Diagnostics.Debug.WriteLine("异步命令已取消");
            }
            catch (Exception ex)
            {
                ViewModelBase.HandleException(ex);
            }
            finally
            {
                SetExecuting(false);
            }
        }

        public void RaiseCanExecuteChanged()
        {
            _canExecuteChanged?.Invoke(this, EventArgs.Empty);
        }

        public event EventHandler? CanExecuteChanged
        {
            add => _canExecuteChanged += value;
            remove => _canExecuteChanged -= value;
        }
    }

    public class AsyncRelayCommand : AsyncRelayCommandBase
    {
        private readonly Func<Task> _execute;
        private readonly Func<bool>? _canExecute;

        public AsyncRelayCommand(Func<Task> execute, Func<bool>? canExecute = null)
        {
            _execute = execute ?? throw new ArgumentNullException(nameof(execute));
            _canExecute = canExecute;
        }

        protected override bool CanExecuteCore() => _canExecute?.Invoke() ?? true;
        protected override Task ExecuteCoreAsync() => _execute();
    }

    public class AsyncRelayCommand<T> : AsyncRelayCommandBase
    {
        private readonly Func<T?, Task> _execute;
        private readonly Func<T?, bool>? _canExecute;
        private T? _currentParameter;

        public AsyncRelayCommand(Func<T?, Task> execute, Func<T?, bool>? canExecute = null)
        {
            _execute = execute ?? throw new ArgumentNullException(nameof(execute));
            _canExecute = canExecute;
        }

        protected override bool CanExecuteCore() => _canExecute?.Invoke(_currentParameter) ?? true;
        protected override Task ExecuteCoreAsync() => _execute(_currentParameter);

        public bool CanExecute(T? parameter)
        {
            _currentParameter = parameter;
            return CanExecute((object?)parameter);
        }

        public async void Execute(T? parameter)
        {
            _currentParameter = parameter;
            Execute((object?)null);
        }
    }
}
