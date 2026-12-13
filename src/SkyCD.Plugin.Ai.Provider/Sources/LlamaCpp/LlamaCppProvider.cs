using SkyCD.Plugin.Ai.Provider.Models;

namespace SkyCD.Plugin.Ai.Provider.Sources.LlamaCpp;

internal sealed class LlamaCppProvider : LocalAiProvider
{
    public LlamaCppProvider()
        : base(AiProviderCatalog.Preset("llamacpp", "llama.cpp", 8080, null, false, null, "CPP", "https://github.com/ggml-org/llama.cpp/blob/master/tools/server/README.md#server-specific-params"),
            "https://github.com/ggml-org/llama.cpp/releases", PackageInstaller.Native("ggml.llamacpp", "llama.cpp"))
    {
    }
}
