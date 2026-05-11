namespace SmartDeployTool.Constants
{
    public static partial class AppConstants
    {
        public static class PowerPlan
        {
            public const string HighPerformance = "8c5e7fda-e8bf-4a96-9a85-a6e23a8c635c";
            public const string PowerSaver = "a1841308-3541-4fab-bc81-f71556f20b4a";
            public const string Balanced = "381b4222-f694-41f0-9685-ff5bb260df2e";
            public const string UltimatePerformance = "e9a42b02-d5df-448d-aa00-03f14749eb61";
        }

        public static class Hibernate
        {
            public const string EnabledChinese = "休眠已启用";
            public const string NotEnabledEnglish = "Hibernation has not been enabled";
            public const string HiberfileSizeEnglish = "The hiberfile size";
        }

        public static class Registry
        {
            public const string WindowsNtCurrentVersion = @"HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\Windows NT\CurrentVersion";
            public const string CurrentMajorVersionNumber = "CurrentMajorVersionNumber";
            public const int Windows10MajorVersion = 10;
        }
    }
}
