namespace SkyCD.Plugin.Ai.OpenAiCompatible.Exceptions;

internal sealed class ProviderReleaseInvalidException()
    : AiProviderException("the provider release is missing a supported asset or failed verification");
