using System.Runtime.CompilerServices;
using System.Threading;
using System.Threading.Tasks;
using SkyCD.Plugin.Ai.Provider.Exceptions;

namespace SkyCD.Plugin.Ai.Provider.Sources;

internal static class ProviderInstallation
{
    private static readonly ConditionalWeakTable<IProviderInstaller, SemaphoreSlim> OperationLocks = new();

    public static async Task<int> RunAsync(IProviderInstaller? installer, ProviderOperation operation, string root,
        CancellationToken cancellationToken)
    {
        if (installer is null)
        {
            throw new ProviderInstallerUnavailableException();
        }

        var operationLock = OperationLocks.GetValue(installer, static _ => new SemaphoreSlim(1, 1));
        await operationLock.WaitAsync(cancellationToken);
        try
        {
            return await installer.RunAsync(operation, root, cancellationToken);
        }
        finally
        {
            operationLock.Release();
        }
    }
}
