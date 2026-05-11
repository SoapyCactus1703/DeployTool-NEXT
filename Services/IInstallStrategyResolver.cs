namespace SmartDeployTool.Services
{
    public interface IInstallStrategyResolver
    {
        IInstallStrategy Resolve(string installerType);
    }
}
