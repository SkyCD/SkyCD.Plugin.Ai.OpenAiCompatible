using System.Collections.Generic;

namespace SkyCD.Plugin.Ai.OpenAiCompatible.Sources.Vllm;

[AiProviderRegistration(70)]
internal sealed class VllmProvider : IAiProvider
{
    public string Id => "vllm";
    public string Name => "vLLM";
    public string DefaultProtocol => "http";
    public string DefaultAddress => "127.0.0.1";
    public int DefaultPort => 8000;
    public string? DefaultModel => "Qwen/Qwen2.5-1.5B-Instruct";
    public IReadOnlyList<string>? SuggestedModels { get; } = ["Qwen/Qwen2.5-1.5B-Instruct", "Qwen/Qwen2.5-7B-Instruct"];
    public string? ApiKeyHelpUrl => "https://docs.vllm.ai/en/stable/serving/online_serving/openai_compatible_server/";
    public string? IconKey => "llm-backend:vllm";
    public string Monogram => "VL";

    public string Source => "https://docs.vllm.ai/en/stable/deployment/docker/";

    public IProviderInstaller? Installer { get; } =
        new DockerInstaller("vllm/vllm-openai:latest");

    public ProviderInstallationInfo? FindSystemInstallation() =>
        ProviderDetection.FindSystemExecutable(["vllm"]);
}
