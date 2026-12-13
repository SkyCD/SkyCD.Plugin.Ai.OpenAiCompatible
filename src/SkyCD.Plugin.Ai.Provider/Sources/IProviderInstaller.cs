using System.Threading;
using System.Threading.Tasks;

namespace SkyCD.Plugin.Ai.Provider.Sources;

internal interface IProviderInstaller
{
    string Name { get; }
    Task<int> RunAsync(ProviderOperation operation, string root, CancellationToken cancellationToken);
}
