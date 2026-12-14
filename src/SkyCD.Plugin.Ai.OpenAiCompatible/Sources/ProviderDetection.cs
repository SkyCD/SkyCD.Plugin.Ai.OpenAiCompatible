using System;
using System.IO;
using System.Linq;

namespace SkyCD.Plugin.Ai.OpenAiCompatible.Sources;

internal static class ProviderDetection
{
    public static ProviderInstallationInfo? FindSystemExecutable(string[] commands, params string[] paths)
    {
        var path = commands.Select(AiProviderServerLauncher.FindOnPath).FirstOrDefault(candidate => candidate is not null)
                   ?? paths.FirstOrDefault(candidate => Path.IsPathFullyQualified(candidate) && File.Exists(candidate));
        return path is null ? null : new(ProviderInstallationKind.System, path);
    }
}
