namespace SkyCD.Plugin.Ai.OpenAiCompatible.Exceptions;

internal sealed class ProviderInstallerUnavailableException()
    : AiProviderException("the package manager is unavailable");
