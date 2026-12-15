using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;

namespace SkyCD.Plugin.Ai.OpenAiCompatible.Sources.KoboldCpp;

[AiProviderRegistration(40)]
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

    public string Id => "koboldcpp";
    public string Name => "KoboldCpp";
    public string DefaultProtocol => "http";
    public string DefaultAddress => "127.0.0.1";
    public int DefaultPort => 5001;
    public string? DefaultModel => null;
    public IReadOnlyList<string>? SuggestedModels => null;
    public string? ApiKeyHelpUrl => "https://github.com/LostRuins/koboldcpp/wiki#can-i-add-authentication";
    public string? IconKey => null;
    public string Monogram => "KC";

    public string Source => "https://github.com/LostRuins/koboldcpp/releases";

    public IProviderInstaller? Installer { get; } =
        AssetSuffix is { } asset ? new ReleaseInstaller("koboldcpp", "LostRuins/koboldcpp", asset) : null;

    public ProviderInstallationInfo? FindSystemInstallation() =>
        ProviderDetection.FindSystemExecutable(["koboldcpp", "koboldcpp-linux-x64", "koboldcpp-mac-arm64"]);
}
