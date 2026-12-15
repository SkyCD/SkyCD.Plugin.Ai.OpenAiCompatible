using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace SkyCD.Plugin.Ai.OpenAiCompatible.Sources;

internal interface IProviderInstaller
{
    string Name { get; }
    Task<IReadOnlyList<ProviderInstallationInfo>> DetectAsync(string root, CancellationToken cancellationToken);
    Task<int> RunAsync(ProviderOperation operation, string root, CancellationToken cancellationToken);
}
