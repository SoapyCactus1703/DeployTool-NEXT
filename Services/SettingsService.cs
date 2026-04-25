using System;
using System.IO;
using System.Text.Json;
using System.Threading;

namespace SmartDeployTool.Services
{
    public interface ISettingsService
    {
        AppSettings Settings { get; }
        void Save();
        void Load();
    }

    public class AppSettings
    {
    }

    public class SettingsService : ISettingsService
    {
        private static readonly string SettingsFilePath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "SmartDeployTool", "settings.json");

        private static readonly JsonSerializerOptions JsonOptions = new()
        {
            WriteIndented = true,
            PropertyNameCaseInsensitive = true
        };

        private readonly object _lock = new();
        private volatile AppSettings _settings;

        public AppSettings Settings => _settings;

        public SettingsService()
        {
            _settings = new AppSettings();
            Load();
        }

        public void Load()
        {
            lock (_lock)
            {
                try
                {
                    if (File.Exists(SettingsFilePath))
                    {
                        var json = File.ReadAllText(SettingsFilePath);
                        var loaded = JsonSerializer.Deserialize<AppSettings>(json, JsonOptions);
                        if (loaded != null)
                        {
                            _settings = loaded;
                        }
                    }
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine($"[Settings] 加载设置失败: {ex.Message}");
                    _settings = new AppSettings();
                }
            }
        }

        public void Save()
        {
            lock (_lock)
            {
                try
                {
                    var dir = Path.GetDirectoryName(SettingsFilePath);
                    if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                    {
                        Directory.CreateDirectory(dir);
                    }

                    var json = JsonSerializer.Serialize(_settings, JsonOptions);
                    File.WriteAllText(SettingsFilePath, json);
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine($"[Settings] 保存设置失败: {ex.Message}");
                }
            }
        }
    }
}
