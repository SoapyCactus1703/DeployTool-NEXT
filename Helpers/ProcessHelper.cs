using System;
using System.Diagnostics;
using System.Runtime.Versioning;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace SmartDeployTool.Helpers
{
    [SupportedOSPlatform("windows")]
    public static class ProcessHelper
    {
        public static async Task RunAsync(string fileName, string arguments, bool runAs = false, CancellationToken ct = default)
        {
            var startInfo = new ProcessStartInfo
            {
                FileName = fileName,
                Arguments = arguments,
                CreateNoWindow = true,
                UseShellExecute = runAs,
                RedirectStandardOutput = !runAs,
                RedirectStandardError = !runAs
            };

            if (runAs)
            {
                startInfo.Verb = "runas";
            }

            using var process = Process.Start(startInfo)
                ?? throw new InvalidOperationException($"无法启动进程: {fileName}");

            RegisterCancellation(process, ct);

            await process.WaitForExitAsync(ct);
        }

        public static async Task<(string Output, string Error)> RunWithOutputAsync(string fileName, string arguments, CancellationToken ct = default)
        {
            var startInfo = new ProcessStartInfo
            {
                FileName = fileName,
                Arguments = arguments,
                CreateNoWindow = true,
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                StandardOutputEncoding = Encoding.GetEncoding(Console.OutputEncoding.CodePage),
                StandardErrorEncoding = Encoding.GetEncoding(Console.OutputEncoding.CodePage)
            };

            using var process = Process.Start(startInfo)
                ?? throw new InvalidOperationException($"无法启动进程: {fileName}");

            RegisterCancellation(process, ct);

            var outputTask = process.StandardOutput.ReadToEndAsync(ct);
            var errorTask = process.StandardError.ReadToEndAsync(ct);

            await process.WaitForExitAsync(ct);

            var output = await outputTask;
            var error = await errorTask;
            return (output, error);
        }

        private static void RegisterCancellation(Process process, CancellationToken ct)
        {
            ct.Register(() =>
            {
                try { if (!process.HasExited) process.Kill(entireProcessTree: true); }
                catch (InvalidOperationException) { }
                catch (System.ComponentModel.Win32Exception) { }
            });
        }
    }
}
