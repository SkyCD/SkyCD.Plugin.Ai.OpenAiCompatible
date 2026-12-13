namespace SkyCD.Plugin.Ai.Provider.Exceptions;

internal sealed class ProviderInstallerUnavailableException()
    : AiProviderException("the package manager is unavailable");
