using SkyCD.Plugin.Ai.Provider.Models;

namespace SkyCD.Plugin.Ai.Provider.Sources.LocalAI;

internal sealed class LocalAIProvider : LocalAiProvider
{
    public LocalAIProvider()
        : base(AiProviderCatalog.Preset("localai", "LocalAI", 8080, "llama-3.2-1b-instruct:q4_k_m", false, ["llama-3.2-1b-instruct:q4_k_m"], "LA", "https://localai.io/docs/administration/authentication/", hasArtwork: false),
            "https://localai.io/docs/start/install/", PackageInstaller.Docker("localai/localai:latest"))
    {
    }
}
