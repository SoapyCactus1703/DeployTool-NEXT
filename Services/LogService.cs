using System;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.IO;
using System.Threading;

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
            _logFolderPath = Path.Combine(appDir, "Data", "Logs");
            
            Directory.CreateDirectory(_logFolderPath);
            
            var logFileName = $"log_{DateTime.Now:yyyyMMdd_HHmmss}.txt";
            _currentLogFile = Path.Combine(_logFolderPath, logFileName);
            
            try
            {
                _logWriter = new StreamWriter(_currentLogFile, true) { AutoFlush = true };
                _logWriter.WriteLine($"========== 西林民高系统工具箱 启动于 {DateTime.Now:yyyy-MM-dd HH:mm:ss} ==========");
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
                        if (LogEntries.Count > 1000)
                        {
                            var removeCount = LogEntries.Count - 900;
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
                    _logWriter?.WriteLine($"[{entry.Timestamp:HH:mm:ss}] [{entry.Level}] {entry.Message}");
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
                var files = Directory.GetFiles(_logFolderPath, "log_*.txt");
                var threshold = DateTime.Now.AddDays(-7);
                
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
                    _logWriter?.WriteLine($"========== 西林民高系统工具箱 关闭于 {DateTime.Now:yyyy-MM-dd HH:mm:ss} ==========");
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
