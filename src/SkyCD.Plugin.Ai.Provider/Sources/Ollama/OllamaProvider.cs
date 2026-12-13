using SkyCD.Plugin.Ai.Provider.Models;

namespace SkyCD.Plugin.Ai.Provider.Sources.Ollama;

internal sealed class OllamaProvider : LocalAiProvider
{
    public OllamaProvider()
        : base(AiProviderCatalog.Preset("ollama", "Ollama", 11434, "llama3.2", true, ["llama3.2", "llama3.1", "qwen3", "gemma3", "mistral"], "OL"),
            "https://ollama.com/download", PackageInstaller.Native("Ollama.Ollama", "ollama"), ("ollama", "serve"))
    {
    }
}
