namespace SmartDeployTool.Constants
{
    public static class AppConstants
    {
        public static class Paths
        {
            public const string DataDir = "Data";
            public const string ConfigDir = "Config";
            public const string PlansDir = "Plans";
            public const string FilesDir = "Files";
            public const string DriversDir = "Drivers";
            public const string LogsDir = "Logs";
            public const string ScriptsDir = "Scripts";
            public const string MsAppsDir = "MsApps";
            public const string AppSettingsFile = "appsettings.yaml";
            public const string RegistryFile = "registry.yaml";
            public const string CustomDeployFile = "custom_deploy.yaml";
            public const string VersionFile = "version.json";
            public const string SdioClientDir = "SDIO_Client";
            public const string SdioServerDriversDir = "SDIO_Server\\drivers";
            public const string PawnIODir = "PawnIO";
            public const string PawnIOInstaller = "PawnIO_setup.exe";
            public const string PawnIOUtilExe = "PawnIOUtil.exe";
            public const string TempFileSuffix = ".tmp";
            public const string LogFilePrefix = "log_";
            public const string LogFileExtension = ".txt";
            public const string LogFileSearchPattern = "log_*.txt";
        }

        public static class Drivers
        {
            public const string SdioX64 = "SDIO_x64_R829.exe";
            public const string SdioX86 = "SDIO_R829.exe";
            public const string SdioX64SearchPattern = "SDIO_x64_*.exe";
            public const string SdioSearchPattern = "SDIO_*.exe";
            public const string SdioScanArgs = "-nogui -verbose:31";
            public const string SdioInstallArgs = "-nogui -autoinstall -autoclose -verbose:31";
            public const string SdioSingleInstallArg = "-install";
            public const string Driver360Args = "-q";
            public const string PawnIOInstallArgs = "-install -silent";
            public const string Intel6to12Gen = "Intel_Graphics_6-12gen";
            public const string Intel3to5Gen = "Intel_Graphics_3-5gen";
            public const string Intel6to12GenKey = "6-12";
            public const string IntelDriverName = "Intel显卡驱动";
            public const string SkipDriverOption = "不安装驱动";
            public const string InstallDriverOption = "安装驱动";
            public const string SdioLogsDir = "logs";
            public const string SdioLogSearchPattern = "*_log.txt";
            public const string SdioEncoding = "GBK";
        }

        public static class Update
        {
            public const string DefaultGiteeRepo = "soapycactus1703SoapyCactus1703/DeployTool";
            public const string GiteeApiBaseUrl = "https://gitee.com/api/v5";
            public const string GiteeReleaseUrlTemplate = "https://gitee.com/{0}/releases";
            public const string OldBackupSuffix = "SmartDeployTool_旧版本.exe";
            public const string UserAgent = "SmartDeployTool-Updater";
            public const string UpdateTempPrefix = "SmartDeployTool_Update_";
            public const string UpdateBatchFile = "update_smart_deploy_tool.bat";
            public const string DefaultReleaseNotes = "暂无更新说明";
        }

        public static class Plans
        {
            public const string OldComputer = "旧电脑";
            public const string NewComputer = "新电脑";
        }

        public static class CustomDeployment
        {
            public const string DisplayName = "自定义部署";
            public const string Description = "用户自定义选择的软件部署";
            public const string Category = "自定义";
            public const string MigratePrompt = "迁移用户文件夹至D盘";
            public const int DriverOrder = 50;
        }

        public static class Defaults
        {
            public const string Version = "1.0";
            public const string SingleItemCategory = "单项功能";
            public const string DefaultSoftwareCategory = "App";
            public const string DriverCategory = "Drivers";
        }

        public static class SpecialItems
        {
            public const string WpsActivationId = "wps_activation";
        }

        public static class ComponentKeys
        {
            public const string Browser = "browser";
            public const string Wps = "wps";
            public const string InputMethod = "input_method";
            public const string Security = "security";
            public const string Activation = "activation";
            public const string Driver = "driver";
        }

        public static class PowerPlan
        {
            public const string HighPerformance = "8c5e7fda-e8bf-4a96-9a85-a6e23a8c635c";
            public const string PowerSaver = "a1841308-3541-4fab-bc81-f71556f20b4a";
            public const string Balanced = "381b4222-f694-41f0-9685-ff5bb260df2e";
            public const string UltimatePerformance = "e9a42b02-d5df-448d-aa00-03f14749eb61";
        }

        public static class Timing
        {
            public const int UpdateCheckDelayMs = 3000;
            public const int ProgressAnimationIntervalMs = 30;
            public const int HardwareUpdateIntervalMs = 1000;
            public const int UptimeUpdateIntervalSeconds = 30;
        }

        public static class Registry
        {
            public const string WindowsNtCurrentVersion = @"HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\Windows NT\CurrentVersion";
            public const string CurrentMajorVersionNumber = "CurrentMajorVersionNumber";
            public const int Windows10MajorVersion = 10;
        }

        public static class Theme
        {
            public const string LightThemeFile = "Themes/QQNTTheme.xaml";
            public const string DarkThemeFile = "Themes/QQNTTheme.Dark.xaml";
            public const string ThemeDictionaryKey = "ThemeDictionary";
            public const string DarkModeValue = "dark";
            public const string LightModeValue = "light";
            public const string ThemeMatchString = "QQNTTheme";
            public const string ExcludeNavButton = "NavButton";
            public const string ExcludeLoadingOverlay = "LoadingOverlay";
            public const string AppearanceSection = "appearance";
            public const string ThemeProperty = "theme";
        }

        public static class Log
        {
            public const string AppName = "西林民高系统工具箱";
            public const string FileDateFormat = "yyyyMMdd_HHmmss";
            public const string EntryDateFormat = "yyyy-MM-dd HH:mm:ss";
            public const string TimeFormat = "HH:mm:ss";
            public const int MaxEntries = 1000;
            public const int RetainedEntries = 900;
            public const int RetentionDays = 7;
        }

        public static class Process
        {
            public const string CmdExe = "cmd.exe";
            public const string PowerCfg = "powercfg";
            public const string ArgsStopUpdateServices = "/c net stop bits && net stop wuauserv";
            public const string ArgsStartUpdateServices = "/c net start wuauserv && net start bits";
        }

        public static class Install
        {
            public const string InstallerTypeAppx = "appx";
            public const string InstallerTypeBatch = "batch";
            public const string InstallerTypeMigrateUsers = "migrate_users";
            public const string InstallerTypeOpenTxt = "open_txt";
            public const string InstallerTypeInfDriver = "inf_driver";
            public const string InstallerTypeDefault = "nsis";
            public const string SuccessMessage = "安装成功";
            public const int ExitCodeRebootRequired = 3010;
            public const int DefaultTimeoutSeconds = 300;
            public const int MinTimeoutSeconds = 30;
            public const int MsAppsTimeoutSeconds = 120;
            public const int ErrorExitCode = -1;
            public const int MaxRetries = 2;
            public const int RetryDelayMs = 2000;
        }

        public static class PawnIO
        {
            public const int WaitMilliseconds = 2000;
            public const int ShortWaitMilliseconds = 1000;
            public const int MaxRetries = 3;
        }

        public static class SdioParsing
        {
            public const string DeviceInfoMarker = "DeviceInfo";
            public const string DriverInfoMarker = "DriverInfo";
            public const string HardwareIdMarker = "HardwareID";
            public const string CompatibleIdMarker = "CompatibleID";
            public const string ManagerPrintStart = "{manager_print";
            public const string ManagerPrintEnd = "}manager_print";

            public static readonly string[] SkipHwidPrefixes =
            {
                "STORAGE\\Volume",
                "SWD\\",
                "HTREE\\",
                "ROOT\\",
                "ACPI\\PNP0C",
                "ACPI\\VEN_PNP&DEV_0C",
                "*PNP0C",
                "ACPI\\GenuineIntel",
                "*GenuineIntel",
                "ACPI\\Processor",
                "GenCdRom",
                "DISPLAY\\",
                "{1ed2bbf9-",
                "{71a27cdd-",
                "HID\\",
            };

            public static readonly string[] SkipNames =
            {
                "Motherboard resources",
                "ACPI Fan",
                "Volume",
                "Local Print Queue",
                "Microsoft Hyper-V",
                "System timer",
                "System CMOS",
                "Programmable interrupt controller",
                "High precision event timer",
                "Numeric data processor",
                "PCI standard host CPU bridge",
                "PCI standard ISA bridge",
                "Composite Bus Enumerator",
                "Microsoft Basic Display Adapter",
            };
        }
    }
}
