using System.Threading;
using System.Threading.Tasks;
using SkyCD.Plugin.Ai.Provider.Models;

namespace SkyCD.Plugin.Ai.Provider.Sources;

internal abstract class LocalAiProvider(AiProviderChoice choice, string? source, IProviderInstaller? installer,
    (string Command, string Arguments)? serverCommand = null)
    : ILocalAiProvider
{
    private readonly SemaphoreSlim operationLock = new(1, 1);

    public AiProviderChoice Choice { get; } = choice;
    public string? Source { get; } = source;
    public string? InstallerName => installer?.Name;
    public (string Command, string Arguments)? ServerCommand { get; } = serverCommand;

    public Task<int> InstallAsync(string root, CancellationToken cancellationToken) =>
        RunAsync(ProviderOperation.Install, root, cancellationToken);

    public Task<int> UpdateAsync(string root, CancellationToken cancellationToken) =>
        RunAsync(ProviderOperation.Update, root, cancellationToken);

    public Task<int> UninstallAsync(string root, CancellationToken cancellationToken) =>
        RunAsync(ProviderOperation.Uninstall, root, cancellationToken);

    private async Task<int> RunAsync(ProviderOperation operation, string root, CancellationToken cancellationToken)
    {
        await operationLock.WaitAsync(cancellationToken);
        try
        {
            return await (installer ?? throw new Exceptions.ProviderInstallerUnavailableException())
                .RunAsync(operation, root, cancellationToken);
        }
        finally
        {
            operationLock.Release();
        }
    }
}
