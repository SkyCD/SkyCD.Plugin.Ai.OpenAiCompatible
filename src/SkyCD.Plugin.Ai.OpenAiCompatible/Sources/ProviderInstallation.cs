using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Threading.Tasks;
using SkyCD.Plugin.Ai.OpenAiCompatible.Exceptions;

namespace SkyCD.Plugin.Ai.OpenAiCompatible.Sources;

internal static class ProviderInstallation
{
    private static readonly ConditionalWeakTable<IProviderInstaller, SemaphoreSlim> OperationLocks = new();

    public static async Task<IReadOnlyList<ProviderInstallationInfo>> DetectAsync(IAiProvider provider, string root,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var installations = new List<ProviderInstallationInfo>();
        if (provider.FindSystemInstallation() is { } system)
        {
            installations.Add(system);
        }

        if (provider.Installer is { } installer)
        {
            var operationLock = GetOperationLock(installer);
            await operationLock.WaitAsync(cancellationToken);
            try
            {
                installations.AddRange(await installer.DetectAsync(root, cancellationToken));
            }
            finally
            {
                operationLock.Release();
            }
        }

        return installations;
    }

    public static async Task<int> RunAsync(IProviderInstaller? installer, ProviderOperation operation, string root,
        CancellationToken cancellationToken)
    {
        if (installer is null)
        {
            throw new ProviderInstallerUnavailableException();
        }

        var operationLock = GetOperationLock(installer);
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

    private static SemaphoreSlim GetOperationLock(IProviderInstaller installer) =>
        OperationLocks.GetValue(installer, static _ => new SemaphoreSlim(1, 1));
}
