using System;
using System.Collections.Generic;
using System.IO;
using System.Windows;
using SmartDeployTool.Constants;
using SmartDeployTool.Models;

namespace SmartDeployTool.Services
{
    public interface IThemeService
    {
        bool IsDarkMode { get; }
        event Action<bool>? ThemeChanged;
        void ToggleTheme();
        void ApplyTheme(string theme);
        void SaveTheme();
    }

    public class ThemeService : IThemeService
    {
        private const string ThemeDictionaryKey = AppConstants.Theme.ThemeDictionaryKey;

        private readonly IAppConfigProvider _configProvider;
        private readonly string _configFilePath;
        private bool _isDarkMode;

        public bool IsDarkMode => _isDarkMode;
        public event Action<bool>? ThemeChanged;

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
            ThemeChanged?.Invoke(_isDarkMode);
        }

        public void ToggleTheme()
        {
            _isDarkMode = !_isDarkMode;
            SwitchResourceDictionary();
            SaveTheme();
            ThemeChanged?.Invoke(_isDarkMode);
        }

        private void SwitchResourceDictionary()
        {
            var app = Application.Current;
            if (app == null) return;

            var themeSource = _isDarkMode ? _configProvider.DarkThemeFile : _configProvider.LightThemeFile;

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
                var themeValue = _isDarkMode ? AppConstants.Theme.DarkModeValue : AppConstants.Theme.LightModeValue;

                var yaml = YamlOptionsProvider.ReadYamlFile(_configFilePath);
                var root = YamlOptionsProvider.Deserializer.Deserialize<Dictionary<string, object>>(yaml);

                if (root != null && root.TryGetValue(AppConstants.Theme.AppearanceSection, out var appearanceObj)
                    && appearanceObj is Dictionary<string, object> appearance)
                {
                    appearance[AppConstants.Theme.ThemeProperty] = themeValue;
                }
                else if (root != null)
                {
                    root[AppConstants.Theme.AppearanceSection] = new Dictionary<string, object>
                    {
                        [AppConstants.Theme.ThemeProperty] = themeValue
                    };
                }

                var newSerializer = new YamlDotNet.Serialization.SerializerBuilder()
                    .WithNamingConvention(YamlDotNet.Serialization.NamingConventions.UnderscoredNamingConvention.Instance)
                    .Build();
                var newYaml = newSerializer.Serialize(root);
                File.WriteAllText(_configFilePath, newYaml);
                _configProvider.Reload();
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"保存主题设置失败: {ex.Message}");
            }
        }
    }
}
