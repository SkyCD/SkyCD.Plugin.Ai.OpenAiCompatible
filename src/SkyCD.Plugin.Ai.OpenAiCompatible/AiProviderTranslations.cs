using SkyCD.SDK.Services;
using System;
using SkyCD.SDK.Capabilities;
using SkyCD.SDK.Localization;

namespace SkyCD.Plugin.Ai.OpenAiCompatible;

public sealed class AiProviderTranslations : IPluginCapability
{
    public AiProviderTranslations(ITranslationService registry)
    {
        ArgumentNullException.ThrowIfNull(registry);
        registry.RegisterCatalog(new EmbeddedTranslationCatalog(typeof(AiProviderTranslations).Assembly,
            "SkyCD.Plugin.Ai.OpenAiCompatible.Translations."));
    }
}
