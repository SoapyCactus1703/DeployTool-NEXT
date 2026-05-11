namespace SmartDeployTool.Constants
{
    public static partial class AppConstants
    {
        public static class Update
        {
            public const string OldBackupSuffix = "SmartDeployTool_旧版本.exe";
            public const string UpdateTempPrefix = "SmartDeployTool_Update_";
            public const string UpdateBatchFile = "update_smart_deploy_tool.bat";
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
            public const int ErrorExitCode = -1;
            public const int MaxRetries = 2;
            public const int RetryDelayMs = 2000;
        }

        public static class Process
        {
            public const string CmdExe = "cmd.exe";
            public const string PowerCfg = "powercfg";
            public const string ArgsStopUpdateServices = "/c net stop bits && net stop wuauserv";
            public const string ArgsStartUpdateServices = "/c net start wuauserv && net start bits";
        }
    }
}
