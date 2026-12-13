using SkyCD.Plugin.Ai.Provider.Models;

namespace SkyCD.Plugin.Ai.Provider.Sources.Vllm;

internal sealed class VllmProvider : IAiProvider
{
    public AiProviderChoice Choice { get; } = AiProviderCatalog.Preset("vllm", "vLLM", 8000, "Qwen/Qwen2.5-1.5B-Instruct",
        false, ["Qwen/Qwen2.5-1.5B-Instruct", "Qwen/Qwen2.5-7B-Instruct"], "VL",
        "https://docs.vllm.ai/en/stable/serving/online_serving/openai_compatible_server/");

    public string Source => "https://docs.vllm.ai/en/stable/deployment/docker/";

    public IProviderInstaller? Installer { get; } =
        new DockerInstaller("vllm/vllm-openai:latest");

    public ProviderInstallationInfo? FindSystemInstallation() =>
        ProviderDetection.FindSystemExecutable(["vllm"]);
}
