using SkyCD.Plugin.Ai.Provider.Models;

namespace SkyCD.Plugin.Ai.Provider.Sources.Custom;

internal sealed class CustomProvider : LocalAiProvider
{
    public CustomProvider()
        : base(AiProviderCatalog.Preset("custom", "Custom local OpenAI-compatible", 8000, null, false, null, "AI", hasArtwork: false),
            null, null)
    {
    }
}
