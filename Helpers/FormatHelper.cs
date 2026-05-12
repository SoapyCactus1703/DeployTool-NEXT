namespace SmartDeployTool.Helpers
{
    using System;

    public static class FormatHelper
    {
        private static readonly char[] DangerousChars = { '&', '|', '<', '>', '(', ')', '^', '%' };

        public static string FormatDiskSize(long bytes)
        {
            var gb = bytes / 1024.0 / 1024.0 / 1024.0;
            if (gb >= 1024)
            {
                return $"{gb / 1024:F1} TB";
            }
            if (gb >= 1)
            {
                return $"{gb:F0} GB";
            }
            var mb = bytes / 1024.0 / 1024.0;
            return mb >= 1 ? $"{mb:F0} MB" : $"{bytes / 1024.0:F0} KB";
        }

        public static string FormatNetworkSpeed(float bytesPerSecond)
        {
            if (bytesPerSecond >= 1024 * 1024)
            {
                return $"{bytesPerSecond / 1024 / 1024:F2} MB/s";
            }
            else if (bytesPerSecond >= 1024)
            {
                return $"{bytesPerSecond / 1024:F1} KB/s";
            }
            else if (bytesPerSecond > 0)
            {
                return $"{bytesPerSecond:F0} B/s";
            }
            return "0 B/s";
        }

        public static string FormatTemperature(float temperature)
        {
            return !float.IsNaN(temperature) && temperature >= 0 ? $"{(int)temperature}°C" : "--°C";
        }

        public static string FormatFrequency(float frequencyMhz)
        {
            return frequencyMhz > 0 ? $"{frequencyMhz / 1000:F2} GHz" : "-- GHz";
        }

        public static string FormatPercent(float value)
        {
            return $"{(int)value}%";
        }

        public static string FormatGpuMemory(float used, float total)
        {
            if (total > 0)
            {
                return $"{used:F1}/{total:F0} GB";
            }
            return used > 0 ? $"{used:F1} GB" : "-- GB";
        }

        public static string FormatMemorySize(float gb)
        {
            if (gb >= 1024)
            {
                return $"{gb / 1024:F1} TB";
            }
            return $"{gb:F0} GB";
        }

        public static string GetMemoryTypeName(int memType)
        {
            return memType switch
            {
                20 => "DDR",
                21 => "DDR2",
                22 => "DDR2 FB-DIMM",
                24 => "DDR3",
                26 => "DDR4",
                27 => "DDR4E",
                28 => "LPDDR4",
                29 => "LPDDR4X",
                30 => "DDR5",
                31 => "LPDDR5",
                34 => "DDR5",
                _ => ""
            };
        }

        public static string EscapeBatchArg(string arg)
        {
            if (string.IsNullOrEmpty(arg)) return arg;

            if (arg.Contains('\r') || arg.Contains('\n'))
                throw new ArgumentException("参数包含非法换行符", nameof(arg));

            foreach (var c in DangerousChars)
            {
                if (arg.Contains(c))
                    throw new ArgumentException($"参数包含危险字符 '{c}'", nameof(arg));
            }

            return arg.Replace("\"", "^\"");
        }
    }
}
