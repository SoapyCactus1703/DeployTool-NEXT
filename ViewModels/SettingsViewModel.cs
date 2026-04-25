using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.Windows.Input;
using SmartDeployTool.Services;

namespace SmartDeployTool.ViewModels
{
    public class SettingsViewModel : ViewModelBase
    {
        private readonly ILogService _logService;
        private readonly NotifyCollectionChangedEventHandler _logEntriesChangedHandler;

        public ObservableCollection<LogEntry> LogEntries => _logService.LogEntries;
        public string LogFilePath => $"日志: {_logService.LogFilePath}";
        public int LogEntryCount => _logService.LogEntries.Count;

        public ICommand ClearLogCommand { get; }

        public SettingsViewModel(ISettingsService settingsService, ILogService logService)
        {
            _logService = logService;

            ClearLogCommand = new RelayCommand(_ => ClearLog());

            _logEntriesChangedHandler = (_, _) => OnPropertyChanged(nameof(LogEntryCount));
            _logService.LogEntries.CollectionChanged += _logEntriesChangedHandler;
        }

        private void ClearLog()
        {
            _logService.LogEntries.Clear();
        }

        public override void Dispose()
        {
            _logService.LogEntries.CollectionChanged -= _logEntriesChangedHandler;
            base.Dispose();
        }
    }
}
