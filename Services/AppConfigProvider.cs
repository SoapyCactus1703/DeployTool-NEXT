using System.IO;
using System.Text.Json;
using System.Threading;
using SmartDeployTool.Constants;
using SmartDeployTool.Models;

namespace SmartDeployTool.Services
{
    public interface IAppConfigProvider
    {
        AppConfiguration Configuration { get; }
        string ServerIp { get; }
        string ShareName { get; }
        string LocalCachePath { get; }
        byte[] GetEncryptedActivationKeyBytes();
        bool IsWpsActivationEncrypted { get; }
        string GiteeRepo { get; }
        string ApiBaseUrl { get; }
        string ReleaseUrlTemplate { get; }
        string UserAgent { get; }
        string DefaultReleaseNotes { get; }
        int CheckDelayMs { get; }
        int HttpTimeoutMinutes { get; }
        string ServerBasePath { get; }
        string NetworkFilesPath { get; }
        string NetworkConfigPath { get; }
        string NetworkPlansPath { get; }
        string NetworkDriversPath { get; }
        List<string> PawnIOUninstallPaths { get; }
        int PawnIOWaitMs { get; }
        int PawnIOShortWaitMs { get; }
        int PawnIOMaxRetries { get; }
        string PawnIOInstallArgs { get; }
        List<string> SdioExecutables { get; }
        string Driver360Filename { get; }
        string SdioScanArgs { get; }
        string SdioInstallArgs { get; }
        string SdioSingleInstallArg { get; }
        string Driver360Args { get; }
        string SdioEncoding { get; }
        string Intel6To12Gen { get; }
        string Intel3To5Gen { get; }
        string Intel6To12GenKey { get; }
        string IntelDriverName { get; }
        int HardwareUpdateIntervalMs { get; }
        int ProgressAnimationIntervalMs { get; }
        int UptimeUpdateIntervalSeconds { get; }
        int DefaultTimeoutSeconds { get; }
        int MinTimeoutSeconds { get; }
        int MsAppsTimeoutSeconds { get; }
        string AppName { get; }
        int LogMaxEntries { get; }
        int LogRetainedEntries { get; }
        int LogRetentionDays { get; }
        int LogFileSizeLimitMb { get; }
        int LogRetainedFileCount { get; }
        int LogCleanupIntervalHours { get; }
        string LightThemeFile { get; }
        string DarkThemeFile { get; }
        void Reload();
    }

    public class AppConfigProvider : IAppConfigProvider
    {
        private volatile AppConfiguration _configuration;
        private readonly string _configFilePath;
        private readonly object _reloadLock = new();

        private AppConfiguration C => _configuration;

        public AppConfiguration Configuration => _configuration;
        public string ServerIp => C.Network.ServerIp;
        public string ShareName => C.Network.ShareName;
        public string LocalCachePath => C.Network.LocalCachePath;
        public byte[] GetEncryptedActivationKeyBytes()
        {
            var key = C.WpsActivation?.ActivationKey ?? string.Empty;
            return string.IsNullOrEmpty(key) ? Array.Empty<byte>() : System.Text.Encoding.UTF8.GetBytes(key);
        }
        public bool IsWpsActivationEncrypted => C.WpsActivation?.Encrypted ?? false;
        public string GiteeRepo => C.Update?.GiteeRepo ?? AppConstants.Update.DefaultGiteeRepo;
        public string ApiBaseUrl => C.Update?.ApiBaseUrl ?? "https://gitee.com/api/v5";
        public string ReleaseUrlTemplate => C.Update?.ReleaseUrlTemplate ?? "https://gitee.com/{0}/releases";
        public string UserAgent => C.Update?.UserAgent ?? "SmartDeployTool-Updater";
        public string DefaultReleaseNotes => C.Update?.DefaultReleaseNotes ?? "暂无更新说明";
        public int CheckDelayMs => C.Update?.CheckDelayMs > 0 ? C.Update.CheckDelayMs : 3000;
        public int HttpTimeoutMinutes => C.Update?.HttpTimeoutMinutes > 0 ? C.Update.HttpTimeoutMinutes : 10;

        public string ServerBasePath => $"\\\\{ServerIp}\\{ShareName}";
        public string NetworkFilesPath => $"\\\\{ServerIp}\\{ShareName}\\{AppConstants.Paths.FilesDir}";
        public string NetworkConfigPath => $"\\\\{ServerIp}\\{ShareName}\\{AppConstants.Paths.ConfigDir}";
        public string NetworkPlansPath => $"\\\\{ServerIp}\\{ShareName}\\{AppConstants.Paths.PlansDir}";
        public string NetworkDriversPath => $"\\\\{ServerIp}\\{ShareName}\\{AppConstants.Paths.DriversDir}";

        public List<string> PawnIOUninstallPaths => C.PawnIO.UninstallPaths;
        public int PawnIOWaitMs => C.PawnIO.WaitMs > 0 ? C.PawnIO.WaitMs : 2000;
        public int PawnIOShortWaitMs => C.PawnIO.ShortWaitMs > 0 ? C.PawnIO.ShortWaitMs : 1000;
        public int PawnIOMaxRetries => C.PawnIO.MaxRetries > 0 ? C.PawnIO.MaxRetries : 3;
        public string PawnIOInstallArgs => C.PawnIO.InstallArgs ?? "-install -silent";

        public List<string> SdioExecutables => C.Drivers.SdioExecutables;
        public string Driver360Filename => C.Drivers.Driver360Filename;
        public string SdioScanArgs => C.Drivers.SdioScanArgs ?? "-nogui -verbose:31";
        public string SdioInstallArgs => C.Drivers.SdioInstallArgs ?? "-nogui -autoinstall -autoclose -verbose:31";
        public string SdioSingleInstallArg => C.Drivers.SdioSingleInstallArg ?? "-install";
        public string Driver360Args => C.Drivers.Driver360Args ?? "-q";
        public string SdioEncoding => C.Drivers.SdioEncoding ?? "GBK";
        public string Intel6To12Gen => C.Drivers.Intel6To12Gen ?? "Intel_Graphics_6-12gen";
        public string Intel3To5Gen => C.Drivers.Intel3To5Gen ?? "Intel_Graphics_3-5gen";
        public string Intel6To12GenKey => C.Drivers.Intel6To12GenKey ?? "6-12";
        public string IntelDriverName => C.Drivers.IntelDriverName ?? "Intel显卡驱动";

        public int HardwareUpdateIntervalMs => C.Timing.HardwareUpdateIntervalMs > 0 ? C.Timing.HardwareUpdateIntervalMs : 1000;
        public int ProgressAnimationIntervalMs => C.Timing.ProgressAnimationIntervalMs > 0 ? C.Timing.ProgressAnimationIntervalMs : 30;
        public int UptimeUpdateIntervalSeconds => C.Timing.UptimeUpdateIntervalSeconds > 0 ? C.Timing.UptimeUpdateIntervalSeconds : 30;

        public int DefaultTimeoutSeconds => C.Install.DefaultTimeoutSeconds > 0 ? C.Install.DefaultTimeoutSeconds : 300;
        public int MinTimeoutSeconds => C.Install.MinTimeoutSeconds > 0 ? C.Install.MinTimeoutSeconds : 30;
        public int MsAppsTimeoutSeconds => C.Install.MsAppsTimeoutSeconds > 0 ? C.Install.MsAppsTimeoutSeconds : 120;

        public string AppName => C.Log.AppName ?? "西林民高系统工具箱";
        public int LogMaxEntries => C.Log.MaxEntries > 0 ? C.Log.MaxEntries : 1000;
        public int LogRetainedEntries => C.Log.RetainedEntries > 0 ? C.Log.RetainedEntries : 900;
        public int LogRetentionDays => C.Log.RetentionDays > 0 ? C.Log.RetentionDays : 7;
        public int LogFileSizeLimitMb => C.Log.FileSizeLimitMb > 0 ? C.Log.FileSizeLimitMb : 10;
        public int LogRetainedFileCount => C.Log.RetainedFileCount > 0 ? C.Log.RetainedFileCount : 10;
        public int LogCleanupIntervalHours => C.Log.CleanupIntervalHours > 0 ? C.Log.CleanupIntervalHours : 1;

        public string LightThemeFile => C.Appearance.LightThemeFile ?? "Themes/QQNTTheme.xaml";
        public string DarkThemeFile => C.Appearance.DarkThemeFile ?? "Themes/QQNTTheme.Dark.xaml";

        public AppConfigProvider()
        {
            _configFilePath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, AppConstants.Paths.DataDir, AppConstants.Paths.ConfigDir, AppConstants.Paths.AppSettingsFile);
            _configuration = LoadConfiguration();
        }

        public void Reload()
        {
            lock (_reloadLock)
            {
                _configuration = LoadConfiguration();
            }
        }

        private AppConfiguration LoadConfiguration()
        {
            try
            {
                System.Diagnostics.Debug.WriteLine($"[Config] 尝试加载配置文件：{_configFilePath}");
                System.Diagnostics.Debug.WriteLine($"[Config] 文件存在：{File.Exists(_configFilePath)}");

                if (File.Exists(_configFilePath))
                {
                    var json = JsonOptionsProvider.ReadJsonFile(_configFilePath);
                    System.Diagnostics.Debug.WriteLine($"[Config] JSON 内容：{json}");

                    var config = JsonSerializer.Deserialize<AppConfiguration>(json, new JsonSerializerOptions
                    {
                        PropertyNameCaseInsensitive = true
                    });
                    if (config != null)
                    {
                        System.Diagnostics.Debug.WriteLine($"[Config] 加载成功，WPS 激活码：{(string.IsNullOrEmpty(config.WpsActivation?.ActivationKey) ? "未配置" : "***")}");
                        return config;
                    }
                }
            }
            catch (System.Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[Config] 加载应用配置失败：{ex.Message}");
                System.Diagnostics.Debug.WriteLine($"[Config] 堆栈跟踪：{ex.StackTrace}");
            }

            return new AppConfiguration();
        }
    }
}
