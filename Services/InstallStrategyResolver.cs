using System.Collections.Generic;
using System.Linq;
using SmartDeployTool.Constants;

namespace SmartDeployTool.Services
{
    public class InstallStrategyResolver : IInstallStrategyResolver
    {
        private readonly Dictionary<string, IInstallStrategy> _strategies;
        private readonly IInstallStrategy _defaultStrategy;

        public InstallStrategyResolver(IEnumerable<IInstallStrategy> strategies)
        {
            _strategies = strategies.ToDictionary(s => s.InstallerType);
            _defaultStrategy = _strategies[AppConstants.Install.InstallerTypeDefault];
        }

        public IInstallStrategy Resolve(string installerType)
        {
            return _strategies.GetValueOrDefault(installerType) ?? _defaultStrategy;
        }
    }
}
