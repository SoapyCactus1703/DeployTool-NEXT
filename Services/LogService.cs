using System;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using Serilog;
using Serilog.Events;
using SmartDeployTool.Constants;

namespace SmartDeployTool.Services
{
    public interface ILogService
    {
        void LogInfo(string message);
        void LogInfo(string messageTemplate, params object[] args);
        void LogWarning(string message);
        void LogWarning(string messageTemplate, params object[] args);
        void LogError(string message);
        void LogError(string messageTemplate, params object[] args);
        void LogDiagnostic(string message);
        ObservableCollection<LogEntry> LogEntries { get; }
        string LogFilePath { get; }
    }

    public class LogEntry
    {
        public DateTime Timestamp { get; set; }
        public string Level { get; set; } = string.Empty;
        public string Message { get; set; } = string.Empty;
    }

    public class LogService : ILogService, IDisposable
    {
        private readonly ILogger _serilogLogger;
        private readonly string _currentLogFile;
        private readonly object _lock = new();
        private readonly Timer? _cleanupTimer;
        private volatile bool _isDisposed;
        private readonly IAppConfigProvider _appConfigProvider;

        public ObservableCollection<LogEntry> LogEntries { get; } = new();
        public string LogFilePath => _currentLogFile;

        public LogService(IAppConfigProvider appConfigProvider)
        {
            _appConfigProvider = appConfigProvider;

            var appDir = AppDomain.CurrentDomain.BaseDirectory;
            var logFolderPath = Path.Combine(appDir, AppConstants.Paths.DataDir, AppConstants.Paths.LogsDir);

            Directory.CreateDirectory(logFolderPath);

            var logFileName = $"{AppConstants.Paths.LogFilePrefix}{DateTime.Now.ToString(AppConstants.Log.FileDateFormat)}{AppConstants.Paths.LogFileExtension}";
            _currentLogFile = Path.Combine(logFolderPath, logFileName);

            _serilogLogger = new LoggerConfiguration()
                .MinimumLevel.Debug()
                .WriteTo.File(
                    _currentLogFile,
                    outputTemplate: "[{Timestamp:HH:mm:ss}] [{Level:u3}] {Message:lj}{NewLine}",
                    fileSizeLimitBytes: _appConfigProvider.LogFileSizeLimitMb * 1024 * 1024,
                    rollOnFileSizeLimit: true,
                    retainedFileCountLimit: _appConfigProvider.LogRetainedFileCount,
                    shared: true)
                .CreateLogger();

            _serilogLogger.Information("{AppName} 启动于 {StartTime}", _appConfigProvider.AppName, DateTime.Now.ToString(AppConstants.Log.EntryDateFormat));

            CleanupOldLogs();

            _cleanupTimer = new Timer(_ => CleanupOldLogs(), null, TimeSpan.FromHours(_appConfigProvider.LogCleanupIntervalHours), TimeSpan.FromHours(_appConfigProvider.LogCleanupIntervalHours));
        }

        public void LogInfo(string message)
        {
            AddLog("INFO", message);
            _serilogLogger.Information("{Message}", message);
        }

        public void LogInfo(string messageTemplate, params object[] args)
        {
            AddLog("INFO", string.Format(messageTemplate, args));
            _serilogLogger.Information(messageTemplate, args);
        }

        public void LogWarning(string message)
        {
            AddLog("WARN", message);
            _serilogLogger.Warning("{Message}", message);
        }

        public void LogWarning(string messageTemplate, params object[] args)
        {
            AddLog("WARN", string.Format(messageTemplate, args));
            _serilogLogger.Warning(messageTemplate, args);
        }

        public void LogError(string message)
        {
            AddLog("ERROR", message);
            _serilogLogger.Error("{Message}", message);
        }

        public void LogError(string messageTemplate, params object[] args)
        {
            AddLog("ERROR", string.Format(messageTemplate, args));
            _serilogLogger.Error(messageTemplate, args);
        }

        public void LogDiagnostic(string message)
        {
            _serilogLogger.Debug("{Message}", message);
        }

        private void AddLog(string level, string message)
        {
            if (_isDisposed) return;

            var entry = new LogEntry
            {
                Timestamp = DateTime.Now,
                Level = level,
                Message = message
            };

            try
            {
                var dispatcher = System.Windows.Application.Current?.Dispatcher;
                if (dispatcher != null && !dispatcher.HasShutdownStarted)
                {
                    dispatcher.InvokeAsync(() =>
                    {
                        if (LogEntries.Count > _appConfigProvider.LogMaxEntries)
                        {
                            var removeCount = LogEntries.Count - _appConfigProvider.LogRetainedEntries;
                            for (int i = 0; i < removeCount; i++)
                            {
                                LogEntries.RemoveAt(0);
                            }
                        }
                        LogEntries.Add(entry);
                    });
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[LogService] UI日志添加失败: {ex.Message}");
            }
        }

        private void CleanupOldLogs()
        {
            try
            {
                var appDir = AppDomain.CurrentDomain.BaseDirectory;
                var logFolderPath = Path.Combine(appDir, AppConstants.Paths.DataDir, AppConstants.Paths.LogsDir);

                if (!Directory.Exists(logFolderPath)) return;

                var files = Directory.GetFiles(logFolderPath, AppConstants.Paths.LogFileSearchPattern);
                var threshold = DateTime.Now.AddDays(-_appConfigProvider.LogRetentionDays);

                foreach (var file in files)
                {
                    try
                    {
                        var info = new FileInfo(file);
                        if (info.CreationTime < threshold)
                        {
                            File.Delete(file);
                        }
                    }
                    catch (Exception ex)
                    {
                        Debug.WriteLine($"[LogService] 删除日志文件失败: {file} - {ex.Message}");
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[LogService] 清理旧日志失败: {ex.Message}");
            }
        }

        public void Dispose()
        {
            _isDisposed = true;
            _cleanupTimer?.Dispose();

            try
            {
                _serilogLogger.Information("{AppName} 关闭于 {StartTime}", _appConfigProvider.AppName, DateTime.Now.ToString(AppConstants.Log.EntryDateFormat));
                (_serilogLogger as IDisposable)?.Dispose();
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[LogService] 释放日志资源失败: {ex.Message}");
            }
        }
    }
}
