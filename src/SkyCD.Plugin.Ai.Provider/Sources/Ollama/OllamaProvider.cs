using System;
using System.IO;
using System.Runtime.InteropServices;
using SkyCD.Plugin.Ai.Provider.Models;

namespace SkyCD.Plugin.Ai.Provider.Sources.Ollama;

internal sealed class OllamaProvider : IAiProvider
{
    private static string? AssetName => (OperatingSystem.IsWindows(), OperatingSystem.IsLinux(),
        OperatingSystem.IsMacOS(), RuntimeInformation.OSArchitecture) switch
    {
        (true, _, _, Architecture.X64) => "ollama-windows-amd64.zip",
        (true, _, _, Architecture.Arm64) => "ollama-windows-arm64.zip",
        (_, true, _, Architecture.X64) => "ollama-linux-amd64.tar.zst",
        (_, true, _, Architecture.Arm64) => "ollama-linux-arm64.tar.zst",
        (_, _, true, Architecture.X64 or Architecture.Arm64) => "ollama-darwin.tgz",
        _ => null
    };

    public AiProviderChoice Choice { get; } = AiProviderCatalog.Preset("ollama", "Ollama", 11434, "llama3.2", true,
        ["llama3.2", "llama3.1", "qwen3", "gemma3", "mistral"], "OL");

    public string Source => "https://github.com/ollama/ollama/releases";

    public IProviderInstaller? Installer { get; } =
        AssetName is { } asset ? new ReleaseInstaller("ollama", "ollama/ollama", asset) : null;

    public (string Command, string Arguments)? ServerCommand => ("ollama", "serve");

    internal static string? FindInstalledExecutable(string installRoot)
    {
        var folder = Path.Combine(installRoot, "ollama");
        var executable = OperatingSystem.IsLinux()
            ? Path.Combine(folder, "bin", "ollama")
            : Path.Combine(folder, OperatingSystem.IsWindows() ? "ollama.exe" : "ollama");
        return File.Exists(executable) ? executable : null;
    }
}
