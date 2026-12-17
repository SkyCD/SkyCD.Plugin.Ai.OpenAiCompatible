using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using SkyCD.Plugin.Ai.OpenAiCompatible.Models;

namespace SkyCD.Plugin.Ai.OpenAiCompatible.Sources;

internal interface IAiProvider
{
    string Id { get; }
    string Name { get; }
    string DefaultProtocol { get; }
    string DefaultAddress { get; }
    int DefaultPort { get; }
    string? DefaultModel { get; }
    IReadOnlyList<string>? SuggestedModels { get; }
    string? ApiKeyHelpUrl { get; }
    string? IconKey { get; }
    string Monogram { get; }
    AiProviderSection Section => AiProviderSection.LocalServers;
    string BasePath => AiProviderCatalog.EndpointPath;
    bool DiscoverModelsDynamically => false;
    string? ModelsPath => null;
    string ApiKeyHeader => "Authorization";
    string ApiKeyPrefix => "Bearer ";
    IReadOnlyDictionary<string, string>? Headers => null;
    string? Source => null;
    IProviderInstaller? Installer => null;
    string? InstallerName => Installer?.Name;
    (string Command, string Arguments)? ServerCommand => null;

    ProviderInstallationInfo? FindSystemInstallation() => null;

    Task<IReadOnlyList<ProviderInstallationInfo>> DetectAsync(string root, CancellationToken cancellationToken) =>
        ProviderInstallation.DetectAsync(this, root, cancellationToken);

    Task<int> InstallAsync(string root, CancellationToken cancellationToken) =>
        ProviderInstallation.RunAsync(Installer, ProviderOperation.Install, root, cancellationToken);

    Task<int> UpdateAsync(string root, CancellationToken cancellationToken) =>
        ProviderInstallation.RunAsync(Installer, ProviderOperation.Update, root, cancellationToken);

    Task<int> UninstallAsync(string root, CancellationToken cancellationToken) =>
        ProviderInstallation.RunAsync(Installer, ProviderOperation.Uninstall, root, cancellationToken);
}
