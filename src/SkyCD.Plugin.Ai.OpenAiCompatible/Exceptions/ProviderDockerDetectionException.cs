namespace SkyCD.Plugin.Ai.OpenAiCompatible.Exceptions;

internal sealed class ProviderDockerDetectionException(int exitCode)
    : AiProviderException($"Docker could not list provider installations (exit code {exitCode})");
