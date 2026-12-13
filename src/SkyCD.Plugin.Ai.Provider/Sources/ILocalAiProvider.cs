using System.Threading;
using System.Threading.Tasks;
using SkyCD.Plugin.Ai.Provider.Models;

namespace SkyCD.Plugin.Ai.Provider.Sources;

internal interface ILocalAiProvider
{
    AiProviderChoice Choice { get; }
    string? Source { get; }
    string? InstallerName { get; }
    (string Command, string Arguments)? ServerCommand { get; }
    Task<int> InstallAsync(string root, CancellationToken cancellationToken);
    Task<int> UpdateAsync(string root, CancellationToken cancellationToken);
    Task<int> UninstallAsync(string root, CancellationToken cancellationToken);
}
