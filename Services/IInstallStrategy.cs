using System.Threading;
using System.Threading.Tasks;
using SmartDeployTool.Models;

namespace SmartDeployTool.Services
{
    public interface IInstallStrategy
    {
        string InstallerType { get; }
        bool SupportsRetry { get; }
        string GetStatusMessage(SoftwareInfo item);
        Task<InstallResult> ExecuteAsync(SoftwareInfo item, string dataPath, CancellationToken ct);
    }
}
