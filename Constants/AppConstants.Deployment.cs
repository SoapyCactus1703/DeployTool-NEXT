namespace SmartDeployTool.Constants
{
    public static partial class AppConstants
    {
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
    }
}
