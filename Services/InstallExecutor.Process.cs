using System;
using System.Threading;
using System.Threading.Tasks;
using SmartDeployTool.Models;

namespace SmartDeployTool.Services
{
    public partial class InstallExecutor
    {
        public void Dispose()
        {
            if (_disposed) return;
            lock (_ctsLock)
            {
                _cts?.Cancel();
                _cts?.Dispose();
                _cts = null;
            }
            _disposed = true;
        }
    }
}
