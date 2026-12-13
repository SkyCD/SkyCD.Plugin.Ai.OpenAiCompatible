using System;
using System.Runtime.InteropServices;
using SkyCD.Plugin.Ai.Provider.Models;

namespace SkyCD.Plugin.Ai.Provider.Sources.LlamaCpp;

internal sealed class LlamaCppProvider : IAiProvider
{
    private static string? AssetSuffix => (OperatingSystem.IsWindows(), OperatingSystem.IsLinux(),
        OperatingSystem.IsMacOS(), RuntimeInformation.OSArchitecture) switch
    {
        (true, _, _, Architecture.X64) => "-bin-win-cpu-x64.zip",
        (true, _, _, Architecture.Arm64) => "-bin-win-cpu-arm64.zip",
        (_, true, _, Architecture.X64) => "-bin-ubuntu-x64.tar.gz",
        (_, true, _, Architecture.Arm64) => "-bin-ubuntu-arm64.tar.gz",
        (_, _, true, Architecture.X64) => "-bin-macos-x64.tar.gz",
        (_, _, true, Architecture.Arm64) => "-bin-macos-arm64.tar.gz",
        _ => null
    };

    public AiProviderChoice Choice { get; } = AiProviderCatalog.Preset("llamacpp", "llama.cpp", 8080, null, false, null, "CPP",
        "https://github.com/ggml-org/llama.cpp/blob/master/tools/server/README.md#server-specific-params");

    public string Source => "https://github.com/ggml-org/llama.cpp/releases";

    public IProviderInstaller? Installer { get; } =
        AssetSuffix is { } asset ? new ReleaseInstaller("llamacpp", "ggml-org/llama.cpp", asset, followNightlyTag: true) : null;

    public ProviderInstallationInfo? FindSystemInstallation() =>
        ProviderDetection.FindSystemExecutable(["llama-server"]);
}
