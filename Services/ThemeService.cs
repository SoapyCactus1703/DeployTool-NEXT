using System;
using System.IO;
using System.Text.Json;
using System.Windows;
using SmartDeployTool.Constants;
using SmartDeployTool.Models;

namespace SmartDeployTool.Services
{
    public interface IThemeService
    {
        bool IsDarkMode { get; }
        void ToggleTheme();
        void ApplyTheme(string theme);
        void SaveTheme();
    }

    public class ThemeService : IThemeService
    {
        private const string LightThemeSource = AppConstants.Theme.LightThemeFile;
        private const string DarkThemeSource = AppConstants.Theme.DarkThemeFile;
        private const string ThemeDictionaryKey = AppConstants.Theme.ThemeDictionaryKey;

        private readonly IAppConfigProvider _configProvider;
        private readonly string _configFilePath;
        private bool _isDarkMode;

        public bool IsDarkMode => _isDarkMode;

        public ThemeService(IAppConfigProvider configProvider)
        {
            _configProvider = configProvider;
            _configFilePath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, AppConstants.Paths.DataDir, AppConstants.Paths.ConfigDir, AppConstants.Paths.AppSettingsFile);
            _isDarkMode = string.Equals(configProvider.Configuration.Appearance?.Theme, AppConstants.Theme.DarkModeValue, StringComparison.OrdinalIgnoreCase);
        }

        public void ApplyTheme(string theme)
        {
            _isDarkMode = string.Equals(theme, AppConstants.Theme.DarkModeValue, StringComparison.OrdinalIgnoreCase);
            SwitchResourceDictionary();
        }

        public void ToggleTheme()
        {
            _isDarkMode = !_isDarkMode;
            SwitchResourceDictionary();
            SaveTheme();
        }

        private void SwitchResourceDictionary()
        {
            var app = Application.Current;
            if (app == null) return;

            var themeSource = _isDarkMode ? DarkThemeSource : LightThemeSource;

            ResourceDictionary? oldThemeDict = null;
            foreach (var dict in app.Resources.MergedDictionaries)
            {
                if (dict.Source != null &&
                    (dict.Source.OriginalString.Contains(AppConstants.Theme.ThemeMatchString) &&
                     !dict.Source.OriginalString.Contains(AppConstants.Theme.ExcludeNavButton) &&
                     !dict.Source.OriginalString.Contains(AppConstants.Theme.ExcludeLoadingOverlay)))
                {
                    oldThemeDict = dict;
                    break;
                }
            }

            var newThemeDict = new ResourceDictionary
            {
                Source = new Uri(themeSource, UriKind.Relative)
            };

            if (oldThemeDict != null)
            {
                var index = app.Resources.MergedDictionaries.IndexOf(oldThemeDict);
                app.Resources.MergedDictionaries.RemoveAt(index);
                app.Resources.MergedDictionaries.Insert(index, newThemeDict);
            }
            else
            {
                app.Resources.MergedDictionaries.Insert(0, newThemeDict);
            }
        }

        public void SaveTheme()
        {
            try
            {
                var config = _configProvider.Configuration;
                config.Appearance ??= new AppearanceConfig();
                config.Appearance.Theme = _isDarkMode ? AppConstants.Theme.DarkModeValue : AppConstants.Theme.LightModeValue;

                var json = File.ReadAllText(_configFilePath);
                using var doc = JsonDocument.Parse(json);
                using var stream = new MemoryStream();
                using (var writer = new Utf8JsonWriter(stream, new JsonWriterOptions { Indented = true }))
                {
                    writer.WriteStartObject();
                    foreach (var prop in doc.RootElement.EnumerateObject())
                    {
                        if (prop.NameEquals(AppConstants.Theme.AppearanceSection))
                        {
                            writer.WritePropertyName(AppConstants.Theme.AppearanceSection);
                            writer.WriteStartObject();
                            writer.WriteString(AppConstants.Theme.ThemeProperty, config.Appearance.Theme);
                            writer.WriteEndObject();
                        }
                        else
                        {
                            prop.WriteTo(writer);
                        }
                    }
                    writer.WriteEndObject();
                }

                File.WriteAllText(_configFilePath, System.Text.Encoding.UTF8.GetString(stream.ToArray()));
                _configProvider.Reload();
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"保存主题设置失败: {ex.Message}");
            }
        }
    }
}
