namespace SkyCD.Plugin.Ai.OpenAiCompatible.Exceptions;

public sealed class MissingProviderMessageContentException() : AiProviderException("the provider response has no message content");
