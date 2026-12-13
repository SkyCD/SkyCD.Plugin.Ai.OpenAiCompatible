using SkyCD.Plugin.Ai.Provider.Models;

namespace SkyCD.Plugin.Ai.Provider.Sources.LocalAI;

internal sealed class LocalAIProvider : IAiProvider
{
    public AiProviderChoice Choice { get; } = AiProviderCatalog.Preset("localai", "LocalAI", 8080, "llama-3.2-1b-instruct:q4_k_m",
        false, ["llama-3.2-1b-instruct:q4_k_m"], "LA", "https://localai.io/docs/administration/authentication/",
        hasArtwork: false);

    public string Source => "https://localai.io/docs/start/install/";

    public IProviderInstaller? Installer { get; } =
        new DockerInstaller("localai/localai:latest");

    public ProviderInstallationInfo? FindSystemInstallation() =>
        ProviderDetection.FindSystemExecutable(["local-ai", "localai"]);
}
