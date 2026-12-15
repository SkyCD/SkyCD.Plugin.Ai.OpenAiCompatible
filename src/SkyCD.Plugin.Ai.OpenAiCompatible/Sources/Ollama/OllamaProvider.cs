using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Runtime.InteropServices;

namespace SkyCD.Plugin.Ai.OpenAiCompatible.Sources.Ollama;

[AiProviderRegistration(10)]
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

    public string Id => "ollama";
    public string Name => "Ollama";
    public string DefaultProtocol => "http";
    public string DefaultAddress => "127.0.0.1";
    public int DefaultPort => 11434;
    public string? DefaultModel => "llama3.2";
    public IReadOnlyList<string>? SuggestedModels { get; } = ["llama3.2", "llama3.1", "qwen3", "gemma3", "mistral"];
    public string? ApiKeyHelpUrl => null;
    public string? IconKey => "llm-backend:ollama";
    public string Monogram => "OL";

    public string Source => "https://github.com/ollama/ollama/releases";

    public IProviderInstaller? Installer { get; } =
        AssetName is { } asset ? new ReleaseInstaller("ollama", "ollama/ollama", asset) : null;

    public (string Command, string Arguments)? ServerCommand => ("ollama", "serve");

    public ProviderInstallationInfo? FindSystemInstallation()
    {
        var home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        string[] paths = OperatingSystem.IsMacOS()
            ? ["/Applications/Ollama.app/Contents/Resources/ollama",
                Path.Combine(home, "Applications/Ollama.app/Contents/Resources/ollama")]
            : OperatingSystem.IsWindows()
                ? [Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs", "Ollama", "ollama.exe"),
                    Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "Ollama", "ollama.exe")]
                : [];
        var installed = ProviderDetection.FindSystemExecutable(["ollama"], paths);
        return installed is null ? null : installed with { Configuration = NormalizeConfiguredHost(Environment.GetEnvironmentVariable("OLLAMA_HOST")) };
    }

    internal static string? NormalizeConfiguredHost(string? value)
    {
        var host = value?.Trim();
        if (string.IsNullOrEmpty(host))
        {
            return null;
        }

        var bareHost = !host.Contains("://", StringComparison.Ordinal);
        if (bareHost)
        {
            if (host.StartsWith(':') && !host.StartsWith("::", StringComparison.Ordinal))
            {
                host = "127.0.0.1" + host;
            }

            host = host == "ollama.com" ? "https://ollama.com" :
                "http://" + (IPAddress.TryParse(host, out var address) &&
                    address.AddressFamily == System.Net.Sockets.AddressFamily.InterNetworkV6 ? $"[{host}]" : host);
        }

        if (!Uri.TryCreate(host, UriKind.Absolute, out var uri) || uri.Scheme is not ("http" or "https") ||
            !string.IsNullOrEmpty(uri.UserInfo) || uri.PathAndQuery != "/" || !string.IsNullOrEmpty(uri.Fragment))
        {
            return null;
        }

        if (bareHost && uri.Scheme == "http" && uri.IsDefaultPort &&
            !host.TrimEnd('/').EndsWith(":80", StringComparison.Ordinal))
        {
            return new UriBuilder(uri) { Port = 11434 }.Uri.GetLeftPart(UriPartial.Authority);
        }

        return host.TrimEnd('/');
    }

    internal static string? FindInstalledExecutable(string installRoot)
    {
        var folder = Path.Combine(installRoot, "ollama");
        var executable = OperatingSystem.IsLinux()
            ? Path.Combine(folder, "bin", "ollama")
            : Path.Combine(folder, OperatingSystem.IsWindows() ? "ollama.exe" : "ollama");
        return File.Exists(executable) ? executable : null;
    }
}
