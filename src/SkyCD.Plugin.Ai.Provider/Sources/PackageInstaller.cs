using System;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;
using SkyCD.Plugin.Ai.Provider.Exceptions;

namespace SkyCD.Plugin.Ai.Provider.Sources;

internal sealed class PackageInstaller(string name, string command, Func<ProviderOperation, string[]> arguments)
    : IProviderInstaller
{
    public string Name { get; } = name;

    public static IProviderInstaller? Native(string wingetId, string brewPackage, bool cask = false)
    {
        if (OperatingSystem.IsWindows())
        {
            return new PackageInstaller("WinGet", "winget", operation =>
            [
                Verb(operation), "--id", wingetId, "--exact", "--source", "winget", "--disable-interactivity"
            ]);
        }

        if (OperatingSystem.IsMacOS() || (OperatingSystem.IsLinux() && !cask))
        {
            return new PackageInstaller("Homebrew", "brew", operation =>
                [Verb(operation), cask ? "--cask" : "--formula", brewPackage]);
        }

        return null;
    }

    public static IProviderInstaller? Docker(string image) =>
        OperatingSystem.IsWindows() || OperatingSystem.IsLinux() || OperatingSystem.IsMacOS()
            ? new PackageInstaller("Docker", "docker", operation =>
                operation == ProviderOperation.Uninstall ? ["image", "rm", image] : ["pull", image])
            : null;

    public async Task<int> RunAsync(ProviderOperation operation, string root, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var executable = AiProviderServerLauncher.FindOnPath(command) ??
                         throw new ProviderInstallerUnavailableException();
        var start = new ProcessStartInfo(executable) { UseShellExecute = false, CreateNoWindow = true };
        foreach (var argument in arguments(operation))
        {
            start.ArgumentList.Add(argument);
        }

        using var process = Process.Start(start) ?? throw new ProviderInstallerUnavailableException();
        // Let the package manager complete its transaction if the Options window is closed.
        await process.WaitForExitAsync(CancellationToken.None);
        return process.ExitCode;
    }

    private static string Verb(ProviderOperation operation) => operation switch
    {
        ProviderOperation.Install => "install",
        ProviderOperation.Update => "upgrade",
        ProviderOperation.Uninstall => "uninstall",
        _ => throw new ArgumentOutOfRangeException(nameof(operation))
    };
}
