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

            using var process = Process.Start(startInfo);
            if (process == null) return;

            RegisterCancellation(process, ct);

            await process.WaitForExitAsync(ct);
        }

        public static async Task<string> RunWithOutputAsync(string fileName, string arguments, CancellationToken ct = default)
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

            using var process = Process.Start(startInfo);
            if (process == null) return string.Empty;

            RegisterCancellation(process, ct);

            var outputTask = process.StandardOutput.ReadToEndAsync(ct);
            var errorTask = process.StandardError.ReadToEndAsync(ct);

            await process.WaitForExitAsync(ct);

            var output = await outputTask;
            _ = await errorTask;
            return output;
        }

        public static async Task<int> RunWithEventsAsync(ProcessStartInfo startInfo, Action<string?>? onOutput, Action<string?>? onError, CancellationToken ct = default)
        {
            using var process = new Process { StartInfo = startInfo };

            if (onOutput != null)
            {
                process.OutputDataReceived += (s, e) => onOutput(e.Data);
            }
            if (onError != null)
            {
                process.ErrorDataReceived += (s, e) => onError(e.Data);
            }

            process.Start();

            if (startInfo.RedirectStandardOutput)
                process.BeginOutputReadLine();
            if (startInfo.RedirectStandardError)
                process.BeginErrorReadLine();

            RegisterCancellation(process, ct);

            await process.WaitForExitAsync(ct);
            return process.ExitCode;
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
