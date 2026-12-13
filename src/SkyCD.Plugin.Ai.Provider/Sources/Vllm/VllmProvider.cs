using SkyCD.Plugin.Ai.Provider.Models;

namespace SkyCD.Plugin.Ai.Provider.Sources.Vllm;

internal sealed class VllmProvider : LocalAiProvider
{
    public VllmProvider()
        : base(AiProviderCatalog.Preset("vllm", "vLLM", 8000, "Qwen/Qwen2.5-1.5B-Instruct", false, ["Qwen/Qwen2.5-1.5B-Instruct", "Qwen/Qwen2.5-7B-Instruct"], "VL", "https://docs.vllm.ai/en/stable/serving/online_serving/openai_compatible_server/"),
            "https://docs.vllm.ai/en/stable/deployment/docker/", PackageInstaller.Docker("vllm/vllm-openai:latest"))
    {
    }
}
