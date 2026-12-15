namespace SkyCD.Plugin.Ai.OpenAiCompatible.Exceptions;

internal sealed class UnsupportedProviderAttachmentException()
    : AiProviderException("The selected provider requires a nonempty image attachment.");
