namespace SkyCD.Plugin.Ai.OpenAiCompatible.Exceptions;

public sealed class AiProviderResponseTooLargeException() : AiProviderException("the provider response exceeded the size limit");
