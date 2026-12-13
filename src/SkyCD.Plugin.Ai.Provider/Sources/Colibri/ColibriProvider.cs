using System;
using System.Runtime.InteropServices;
using SkyCD.Plugin.Ai.Provider.Models;

namespace SkyCD.Plugin.Ai.Provider.Sources.Colibri;

internal sealed class ColibriProvider : IAiProvider
{
    private static string? AssetSuffix => (OperatingSystem.IsWindows(), OperatingSystem.IsLinux(),
        OperatingSystem.IsMacOS(), RuntimeInformation.ProcessArchitecture) switch
    {
        (true, _, _, Architecture.X64) => "-windows-x86_64.zip",
        (_, true, _, Architecture.X64) => "-linux-x86_64.tar.gz",
        (_, true, _, Architecture.Arm64) => "-linux-aarch64.tar.gz",
        (_, _, true, Architecture.Arm64) => "-macos-arm64.tar.gz",
        _ => null
    };

    public AiProviderChoice Choice { get; } = AiProviderCatalog.Preset("colibri", "Colibri", 8000, "glm-5.2", true,
        ["glm-5.2", "qwen3.6", "deepseek-v4-flash"], "CO");

    public string Source => "https://github.com/JustVugg/colibri/releases";

    public IProviderInstaller? Installer { get; } =
        AssetSuffix is { } asset ? new ReleaseInstaller("colibri", "JustVugg/colibri", asset) : null;

    public (string Command, string Arguments)? ServerCommand => ("coli", "serve");

    public ProviderInstallationInfo? FindSystemInstallation() =>
        ProviderDetection.FindSystemExecutable(["coli"]);
}
