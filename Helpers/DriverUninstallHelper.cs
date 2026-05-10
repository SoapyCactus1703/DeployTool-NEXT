using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Runtime.Versioning;
using SmartDeployTool.Services;

namespace SmartDeployTool.Helpers
{
    [SupportedOSPlatform("windows")]
    public static class DriverUninstallHelper
    {
        public static DriverUninstallResult UninstallPawnIO(IAppConfigProvider? appConfigProvider)
        {
            var uninstallPaths = appConfigProvider?.PawnIOUninstallPaths ??
                new List<string> { @"C:\Program Files\PawnIO\uninstall.exe", @"C:\Program Files (x86)\PawnIO\uninstall.exe" };

            string? foundPath = null;
            foreach (var path in uninstallPaths)
            {
                if (File.Exists(path))
                {
                    foundPath = path;
                    break;
                }
            }

            if (foundPath == null)
            {
                return DriverUninstallResult.NotFound();
            }

            try
            {
                var psi = new ProcessStartInfo
                {
                    FileName = foundPath,
                    Arguments = "-uninstall -silent",
                    UseShellExecute = true,
                    Verb = "runas"
                };
                using (Process.Start(psi)) { }
                return DriverUninstallResult.Success();
            }
            catch (Exception ex)
            {
                return DriverUninstallResult.Failed(ex.Message);
            }
        }
    }

    public class DriverUninstallResult
    {
        public DriverUninstallStatus Status { get; }
        public string? ErrorMessage { get; }

        private DriverUninstallResult(DriverUninstallStatus status, string? errorMessage = null)
        {
            Status = status;
            ErrorMessage = errorMessage;
        }

        public static DriverUninstallResult Success() => new(DriverUninstallStatus.Success);
        public static DriverUninstallResult NotFound() => new(DriverUninstallStatus.NotFound);
        public static DriverUninstallResult Failed(string message) => new(DriverUninstallStatus.Failed, message);
    }

    public enum DriverUninstallStatus
    {
        Success,
        NotFound,
        Failed
    }
}
