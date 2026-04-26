using System;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.IO;
using System.Threading;
using SmartDeployTool.Constants;

namespace SmartDeployTool.Services
{
    public interface ILogService
    {
        void LogInfo(string message);
        void LogWarning(string message);
        void LogError(string message);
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
        private readonly string _logFolderPath;
        private readonly string _currentLogFile;
        private readonly object _lock = new();
        private readonly Timer? _cleanupTimer;
        private readonly StreamWriter? _logWriter;
        private volatile bool _isDisposed;

        public ObservableCollection<LogEntry> LogEntries { get; } = new();
        public string LogFilePath => _currentLogFile;

        public LogService()
        {
            var appDir = AppDomain.CurrentDomain.BaseDirectory;
            _logFolderPath = Path.Combine(appDir, AppConstants.Paths.DataDir, AppConstants.Paths.LogsDir);
            
            Directory.CreateDirectory(_logFolderPath);
            
            var logFileName = $"{AppConstants.Paths.LogFilePrefix}{DateTime.Now.ToString(AppConstants.Log.FileDateFormat)}{AppConstants.Paths.LogFileExtension}";
            _currentLogFile = Path.Combine(_logFolderPath, logFileName);
            
            try
            {
                _logWriter = new StreamWriter(_currentLogFile, true) { AutoFlush = true };
                _logWriter.WriteLine($"========== {AppConstants.Log.AppName} 启动于 {DateTime.Now.ToString(AppConstants.Log.EntryDateFormat)} ==========");
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[LogService] 创建日志写入器失败: {ex.Message}");
            }

            CleanupOldLogs();
            
            _cleanupTimer = new Timer(_ => CleanupOldLogs(), null, TimeSpan.FromHours(1), TimeSpan.FromHours(1));
        }

        public void LogInfo(string message)
        {
            AddLog("INFO", message);
            Debug.WriteLine($"[INFO] {message}");
        }

        public void LogWarning(string message)
        {
            AddLog("WARN", message);
            Debug.WriteLine($"[WARN] {message}");
        }

        public void LogError(string message)
        {
            AddLog("ERROR", message);
            Debug.WriteLine($"[ERROR] {message}");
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
                        if (LogEntries.Count > AppConstants.Log.MaxEntries)
                        {
                            var removeCount = LogEntries.Count - AppConstants.Log.RetainedEntries;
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
                System.Diagnostics.Debug.WriteLine($"[LogService] UI日志添加失败: {ex.Message}");
            }

            WriteToFile(entry);
        }

        private void WriteToFile(LogEntry entry)
        {
            try
            {
                lock (_lock)
                {
                    _logWriter?.WriteLine($"[{entry.Timestamp.ToString(AppConstants.Log.TimeFormat)}] [{entry.Level}] {entry.Message}");
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[LogService] 写入日志文件失败: {ex.Message}");
            }
        }

        private void CleanupOldLogs()
        {
            try
            {
                var files = Directory.GetFiles(_logFolderPath, AppConstants.Paths.LogFileSearchPattern);
                var threshold = DateTime.Now.AddDays(-AppConstants.Log.RetentionDays);
                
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
                        System.Diagnostics.Debug.WriteLine($"[LogService] 删除日志文件失败: {file} - {ex.Message}");
                    }
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[LogService] 清理旧日志失败: {ex.Message}");
            }
        }

        public void Dispose()
        {
            _isDisposed = true;
            _cleanupTimer?.Dispose();
            
            try
            {
                lock (_lock)
                {
                    _logWriter?.WriteLine($"========== {AppConstants.Log.AppName} 关闭于 {DateTime.Now.ToString(AppConstants.Log.EntryDateFormat)} ==========");
                    _logWriter?.WriteLine();
                    _logWriter?.Flush();
                    _logWriter?.Dispose();
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[LogService] 释放日志资源失败: {ex.Message}");
            }
        }
    }
}
