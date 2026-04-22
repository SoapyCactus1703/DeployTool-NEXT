using System.Collections.ObjectModel;
using System.Windows.Input;
using SmartDeployTool.Services;

namespace SmartDeployTool.ViewModels
{
    public class SettingsViewModel : ViewModelBase
    {
        private readonly ISettingsService _settingsService;
        private readonly ILogService _logService;

        public ObservableCollection<LogEntry> LogEntries => _logService.LogEntries;
        public string LogFilePath => $"日志: {_logService.LogFilePath}";
        public int LogEntryCount => _logService.LogEntries.Count;

        public ICommand ClearLogCommand { get; }

        public SettingsViewModel(ISettingsService settingsService, ILogService logService)
        {
            _settingsService = settingsService;
            _logService = logService;

            ClearLogCommand = new RelayCommand(_ => ClearLog());

            _logService.LogEntries.CollectionChanged += (_, _) => OnPropertyChanged(nameof(LogEntryCount));
        }

        private void ClearLog()
        {
            _logService.LogEntries.Clear();
        }
    }
}
