using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using SmartDeployTool.Constants;
using SmartDeployTool.Models;

namespace SmartDeployTool.Services
{
    public partial class InstallExecutor
    {
        private string? DetectArchiveType(string fileName)
        {
            if (string.IsNullOrEmpty(fileName)) return null;

            if (fileName.EndsWith(".tar.gz", StringComparison.OrdinalIgnoreCase)) return "tar_gz";
            if (fileName.EndsWith(".tgz", StringComparison.OrdinalIgnoreCase)) return "tar_gz";

            var ext = Path.GetExtension(fileName).ToLowerInvariant();

            return ext switch
            {
                ".zip" => "zip",
                ".rar" => "rar",
                ".7z" => "7z",
                ".tar" => "tar",
                ".gz" => "gz",
                _ => null
            };
        }
    }
}
