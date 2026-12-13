using System;
using System.Runtime.InteropServices;
using SkyCD.Plugin.Ai.Provider.Models;

namespace SkyCD.Plugin.Ai.Provider.Sources.KoboldCpp;

internal sealed class KoboldCppProvider : IAiProvider
{
    private static string? AssetSuffix => (OperatingSystem.IsWindows(), OperatingSystem.IsLinux(),
        OperatingSystem.IsMacOS(), RuntimeInformation.ProcessArchitecture) switch
    {
        (true, _, _, Architecture.X64) => "koboldcpp.exe",
        (_, true, _, Architecture.X64) => "koboldcpp-linux-x64",
        (_, _, true, Architecture.Arm64) => "koboldcpp-mac-arm64",
        _ => null
    };

    public AiProviderChoice Choice { get; } = AiProviderCatalog.Preset("koboldcpp", "KoboldCpp", 5001, null, false, null, "KC",
        "https://github.com/LostRuins/koboldcpp/wiki#can-i-add-authentication", hasArtwork: false);

    public string Source => "https://github.com/LostRuins/koboldcpp/releases";

    public IProviderInstaller? Installer { get; } =
        AssetSuffix is { } asset ? new ReleaseInstaller("koboldcpp", "LostRuins/koboldcpp", asset) : null;

    public ProviderInstallationInfo? FindSystemInstallation() =>
        ProviderDetection.FindSystemExecutable(["koboldcpp", "koboldcpp-linux-x64", "koboldcpp-mac-arm64"]);
}
