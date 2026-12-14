using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;

namespace SkyCD.Plugin.Ai.OpenAiCompatible.Sources.LlamaCpp;

[AiProviderRegistration(30)]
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

    public string Id => "llamacpp";
    public string Name => "llama.cpp";
    public string DefaultProtocol => "http";
    public string DefaultAddress => "127.0.0.1";
    public int DefaultPort => 8080;
    public string? DefaultModel => null;
    public IReadOnlyList<string>? SuggestedModels => null;
    public string? ApiKeyHelpUrl => "https://github.com/ggml-org/llama.cpp/blob/master/tools/server/README.md#server-specific-params";
    public string? IconKey => "llm-backend:llamacpp";
    public string Monogram => "CPP";

    public string Source => "https://github.com/ggml-org/llama.cpp/releases";

    public IProviderInstaller? Installer { get; } =
        AssetSuffix is { } asset ? new ReleaseInstaller("llamacpp", "ggml-org/llama.cpp", asset, followNightlyTag: true) : null;

    public ProviderInstallationInfo? FindSystemInstallation() =>
        ProviderDetection.FindSystemExecutable(["llama-server"]);
}
