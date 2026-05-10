using System;
using System.Threading;
using System.Threading.Tasks;

namespace SmartDeployTool.Services
{
    public static class SafeExecuteHelper
    {
        public static async Task SafeExecuteAsync(this ILogService logService, Func<Task> action, string operationName, CancellationToken ct = default)
        {
            try
            {
                await action().ConfigureAwait(false);
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested)
            {
                logService.LogInfo($"{operationName}已取消");
            }
            catch (Exception ex)
            {
                logService.LogWarning($"{operationName}失败: {ex.Message}");
            }
        }

        public static async Task<T?> SafeExecuteAsync<T>(this ILogService logService, Func<Task<T>> action, string operationName, T? defaultValue = default, CancellationToken ct = default)
        {
            try
            {
                return await action().ConfigureAwait(false);
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested)
            {
                logService.LogInfo($"{operationName}已取消");
                return defaultValue;
            }
            catch (Exception ex)
            {
                logService.LogWarning($"{operationName}失败: {ex.Message}");
                return defaultValue;
            }
        }
    }
}
