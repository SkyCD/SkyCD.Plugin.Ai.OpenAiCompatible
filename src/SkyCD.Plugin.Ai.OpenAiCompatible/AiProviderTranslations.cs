using SkyCD.SDK.Localization;
using System;
using SkyCD.SDK.Plugins;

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
