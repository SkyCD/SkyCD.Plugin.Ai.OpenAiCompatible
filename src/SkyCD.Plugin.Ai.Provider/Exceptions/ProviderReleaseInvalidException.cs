namespace SkyCD.Plugin.Ai.Provider.Exceptions;

internal sealed class ProviderReleaseInvalidException()
    : AiProviderException("the provider release is missing a supported asset or failed verification");
