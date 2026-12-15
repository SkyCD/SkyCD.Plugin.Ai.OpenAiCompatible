using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;
using SkyCD.Plugin.Ai.OpenAiCompatible.Exceptions;

namespace SkyCD.Plugin.Ai.OpenAiCompatible.Sources;

internal sealed class DockerInstaller(string image) : IProviderInstaller
{
    public string Name => "Docker";

    public Task<IReadOnlyList<ProviderInstallationInfo>> DetectAsync(string root, CancellationToken cancellationToken) =>
        DockerDetection.DetectAsync(image, cancellationToken);

    public async Task<int> RunAsync(ProviderOperation operation, string root, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var executable = AiProviderServerLauncher.FindOnPath("docker") ??
                         throw new ProviderInstallerUnavailableException();
        var start = new ProcessStartInfo(executable) { UseShellExecute = false, CreateNoWindow = true };
        string[] arguments = operation == ProviderOperation.Uninstall ? ["image", "rm", image] : ["pull", image];
        foreach (var argument in arguments)
        {
            start.ArgumentList.Add(argument);
        }

        using var process = Process.Start(start) ?? throw new ProviderInstallerUnavailableException();
        // Let Docker complete the image operation if the Options window is closed.
        await process.WaitForExitAsync(CancellationToken.None);
        return process.ExitCode;
    }
}
