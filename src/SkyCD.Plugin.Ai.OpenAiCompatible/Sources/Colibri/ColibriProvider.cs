using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;

namespace SkyCD.Plugin.Ai.OpenAiCompatible.Sources.Colibri;

[AiProviderRegistration(20)]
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

    public string Id => "colibri";
    public string Name => "Colibri";
    public string DefaultProtocol => "http";
    public string DefaultAddress => "127.0.0.1";
    public int DefaultPort => 8000;
    public string? DefaultModel => "glm-5.2";
    public IReadOnlyList<string>? SuggestedModels { get; } = ["glm-5.2", "qwen3.6", "deepseek-v4-flash"];
    public string? ApiKeyHelpUrl => null;
    public string? IconKey => "llm-backend:colibri";
    public string Monogram => "CO";

    public string Source => "https://github.com/JustVugg/colibri/releases";

    public IProviderInstaller? Installer { get; } =
        AssetSuffix is { } asset ? new ReleaseInstaller("colibri", "JustVugg/colibri", asset) : null;

    public (string Command, string Arguments)? ServerCommand => ("coli", "serve");

    public ProviderInstallationInfo? FindSystemInstallation() =>
        ProviderDetection.FindSystemExecutable(["coli"]);
}
