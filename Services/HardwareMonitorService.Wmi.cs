using System;
using System.Management;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;

namespace SmartDeployTool.Services
{
    internal static class NativeMethods
    {
        [DllImport("kernel32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool GetFirmwareType(ref uint firmwareType);
    }

    [SupportedOSPlatform("windows")]
    public partial class HardwareMonitorService
    {
        private T? ExecuteWmiQuery<T>(string query, Func<ManagementObject, T> mapper) where T : struct
        {
            try
            {
                using var searcher = new ManagementObjectSearcher(query);
                foreach (ManagementObject obj in searcher.Get())
                {
                    using (obj)
                        return mapper(obj);
                }
            }
            catch (Exception ex)
            {
                _logService.LogDiagnostic($"[WMI] 查询失败 ({query}): {ex.Message}");
            }
            return null;
        }

        private T? ExecuteWmiQueryRef<T>(string query, Func<ManagementObject, T?> mapper) where T : class
        {
            try
            {
                using var searcher = new ManagementObjectSearcher(query);
                foreach (ManagementObject obj in searcher.Get())
                {
                    using (obj)
                        return mapper(obj);
                }
            }
            catch (Exception ex)
            {
                _logService.LogDiagnostic($"[WMI] 查询失败 ({query}): {ex.Message}");
            }
            return null;
        }
    }
}
