namespace SkyCD.Plugin.Ai.Provider.Exceptions;

internal sealed class ProviderDockerDetectionException(int exitCode)
    : AiProviderException($"Docker could not list provider installations (exit code {exitCode})");
