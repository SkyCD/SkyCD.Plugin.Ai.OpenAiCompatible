using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using SkyCD.SDK.Services;
using SkyCD.Plugin.Ai.OpenAiCompatible.Models;
using SkyCD.Plugin.Ai.OpenAiCompatible.Sources.Ollama;

namespace SkyCD.Plugin.Ai.OpenAiCompatible.Sources;

/// <summary>Starts an allowlisted local provider server when its CLI is installed.</summary>
internal static class AiProviderServerLauncher
{
    public static async Task<string?> StartAsync(AiProviderSettings settings, string installRoot,
        IRuntimeManager? runtimes, CancellationToken cancellationToken)
    {
        var provider = AiProviderCatalog.Find(settings.ProviderId);
        if (provider is null)
        {
            return "Select a supported provider.";
        }

        if (!provider.CanStartServer || AiProviderCatalog.ServerCommand(provider.Id) is not { } launch)
        {
            return $"{provider.Name} does not support starting its server from SkyCD.";
        }

        var executable = (provider.Id == "ollama" ? OllamaProvider.FindInstalledExecutable(installRoot) : null)
                         ?? FindOnPath(launch.Command);
        var portableColi = Path.Combine(installRoot, "colibri", "coli");
        var usePortable = provider.Id == "colibri" && File.Exists(portableColi);
        try
        {
            if (usePortable)
            {
                executable = runtimes is null
                    ? FindOnPath(OperatingSystem.IsWindows() ? "python" : "python3")
                    : await runtimes.ResolveRuntimePathAsync(RuntimeKind.Python, cancellationToken: cancellationToken);
                if (executable is null)
                    return runtimes is null
                        ? "Python was not found on PATH. Colibri needs Python to start its server."
                        : "Colibri needs Python to start its server. Check the selected runtime in SkyCD Options.";
            }
            if (executable is null)
            {
                return $"The '{launch.Command}' command was not found on PATH. Install {provider.Name} or start its server manually.";
            }

            var start = new ProcessStartInfo(executable)
            {
                UseShellExecute = true,
                CreateNoWindow = true
            };
            if (usePortable)
            {
                start.ArgumentList.Add(portableColi);
            }

            start.ArgumentList.Add(launch.Arguments);
            using var process = Process.Start(start);
            return process is null ? $"The {provider.Name} server could not be started." : null;
        }
        catch (Exception exception) when (exception is System.ComponentModel.Win32Exception or IOException
                                              or UnauthorizedAccessException or InvalidOperationException or HttpRequestException)
        {
            return $"The {provider.Name} server could not be started: {exception.Message}";
        }
    }

    internal static string? FindOnPath(string command)
    {
        var extensions = OperatingSystem.IsWindows()
            ? (System.Environment.GetEnvironmentVariable("PATHEXT") ?? ".COM;.EXE;.BAT;.CMD")
                .Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            : [string.Empty];
        var path = (Environment.GetEnvironmentVariable("PATH") ?? string.Empty)
            .Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        foreach (var directory in path.Concat(AdditionalExecutableDirectories()))
        {
            foreach (var extension in extensions)
            {
                var candidate = Path.Combine(directory, command + extension);
                if (File.Exists(candidate))
                {
                    return candidate;
                }
            }
        }

        return null;
    }

    private static string[] AdditionalExecutableDirectories() =>
        OperatingSystem.IsMacOS() || OperatingSystem.IsLinux() ? ["/usr/local/bin"] : [];
}
