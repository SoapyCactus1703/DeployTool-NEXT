namespace SmartDeployTool.Constants
{
    public static partial class AppConstants
    {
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
