using System.Collections.Generic;

namespace SkyCD.Plugin.Ai.OpenAiCompatible.Sources.LocalAI;

[AiProviderRegistration(60)]
internal sealed class LocalAIProvider : IAiProvider
{
    public string Id => "localai";
    public string Name => "LocalAI";
    public string DefaultProtocol => "http";
    public string DefaultAddress => "127.0.0.1";
    public int DefaultPort => 8080;
    public string? DefaultModel => "llama-3.2-1b-instruct:q4_k_m";
    public IReadOnlyList<string>? SuggestedModels { get; } = ["llama-3.2-1b-instruct:q4_k_m"];
    public string? ApiKeyHelpUrl => "https://localai.io/docs/administration/authentication/";
    public string? IconKey => null;
    public string Monogram => "LA";

    public string Source => "https://localai.io/docs/start/install/";

    public IProviderInstaller? Installer { get; } =
        new DockerInstaller("localai/localai:latest");

    public ProviderInstallationInfo? FindSystemInstallation() =>
        ProviderDetection.FindSystemExecutable(["local-ai", "localai"]);
}
