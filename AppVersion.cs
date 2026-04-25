using System.Reflection;

namespace SmartDeployTool
{
    public static class AppVersion
    {
        private static readonly string _version = GetAssemblyVersion();
        private static readonly string _suffix = GetAssemblyVersionSuffix();

        public static string Version => _version;
        public static string Suffix => _suffix;
        public static string Author => "带点橘子味的馒头";
        public static string Organization => "电教处";
        public static string Description => "西林民高系统工具箱";

        public static string FullVersion => string.IsNullOrEmpty(Suffix) ? $"v{Version}" : $"v{Version} {Suffix}";
        public static string DisplayVersion => $"v{Version}";
        public static string Title => $"{Description} {FullVersion}";

        private static string GetAssemblyVersion()
        {
            var version = Assembly.GetExecutingAssembly().GetName().Version;
            return version != null ? $"{version.Major}.{version.Minor}.{version.Build}" : "1.0.0";
        }

        private static string GetAssemblyVersionSuffix()
        {
            var attr = Assembly.GetExecutingAssembly()
                .GetCustomAttribute<AssemblyInformationalVersionAttribute>();
            if (attr?.InformationalVersion == null) return "";

            var infoVersion = attr.InformationalVersion;
            var dashIndex = infoVersion.IndexOf('-');
            return dashIndex >= 0 ? infoVersion[(dashIndex + 1)..] : "";
        }
    }
}
