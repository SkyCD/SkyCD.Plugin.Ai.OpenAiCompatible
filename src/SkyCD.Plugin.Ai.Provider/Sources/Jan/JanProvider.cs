using System;
using System.IO;
using System.Runtime.InteropServices;
using SkyCD.Plugin.Ai.Provider.Models;

namespace SkyCD.Plugin.Ai.Provider.Sources.Jan;

internal sealed class JanProvider : IAiProvider
{
    private static string? AssetSuffix => (OperatingSystem.IsLinux(), OperatingSystem.IsMacOS(),
        RuntimeInformation.OSArchitecture) switch
    {
        (true, _, Architecture.X64) => "_amd64.AppImage",
        (_, true, Architecture.X64 or Architecture.Arm64) => "Jan.app.tar.gz",
        _ => null
    };

    public AiProviderChoice Choice { get; } = AiProviderCatalog.Preset("jan", "Jan", 1337, null, false, null, "JAN");

    public string Source => "https://jan.ai/download";

    public IProviderInstaller? Installer { get; } =
        AssetSuffix is { } asset ? new ReleaseInstaller("jan", "janhq/jan", asset) : null;

    public ProviderInstallationInfo? FindSystemInstallation()
    {
        var home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        string[] paths = OperatingSystem.IsMacOS()
            ? ["/Applications/Jan.app/Contents/MacOS/Jan", Path.Combine(home, "Applications/Jan.app/Contents/MacOS/Jan")]
            : OperatingSystem.IsWindows()
                ? [Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "Jan", "jan.exe"),
                    Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs", "Jan", "jan.exe")]
                : [];
        return ProviderDetection.FindSystemExecutable(["jan", "Jan"], paths);
    }
}
