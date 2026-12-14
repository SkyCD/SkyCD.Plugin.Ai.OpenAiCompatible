using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;
using SkyCD.Plugin.Ai.OpenAiCompatible.Exceptions;

namespace SkyCD.Plugin.Ai.OpenAiCompatible.Sources;

internal static class DockerDetection
{
    public static async Task<IReadOnlyList<ProviderInstallationInfo>> DetectAsync(string image, CancellationToken token)
    {
        var executable = AiProviderServerLauncher.FindOnPath("docker");
        if (executable is null)
        {
            return [];
        }

        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(token);
        deadline.CancelAfter(TimeSpan.FromSeconds(5));
        var lines = await ListAsync(executable,
            ["container", "ls", "--all", "--filter", $"ancestor={image}", "--format", "{{.Names}}\t{{.Ports}}"],
            deadline.Token);
        var results = new List<ProviderInstallationInfo>();
        foreach (var line in lines)
        {
            var fields = line.Split('\t', 2, StringSplitOptions.TrimEntries);
            results.Add(new(ProviderInstallationKind.DockerContainer, fields[0],
                fields.Length == 2 && fields[1].Length > 0 ? fields[1] : null));
        }

        if (results.Count == 0 &&
            (await ListAsync(executable, ["image", "ls", "--quiet", image], deadline.Token)).Length > 0)
        {
            results.Add(new(ProviderInstallationKind.DockerImage, image));
        }

        return results;
    }

    private static async Task<string[]> ListAsync(string executable, string[] arguments, CancellationToken token)
    {
        var start = new ProcessStartInfo(executable)
        {
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true
        };
        foreach (var argument in arguments)
        {
            start.ArgumentList.Add(argument);
        }

        using var process = Process.Start(start);
        if (process is null)
        {
            throw new ProviderInstallerUnavailableException();
        }

        try
        {
            var output = process.StandardOutput.ReadToEndAsync(token);
            var errors = process.StandardError.ReadToEndAsync(token);
            await Task.WhenAll(output, errors, process.WaitForExitAsync(token));
            if (process.ExitCode != 0)
            {
                throw new ProviderDockerDetectionException(process.ExitCode);
            }

            return (await output).Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        }
        finally
        {
            if (!process.HasExited)
            {
                process.Kill();
                await process.WaitForExitAsync(CancellationToken.None);
            }
        }
    }
}
