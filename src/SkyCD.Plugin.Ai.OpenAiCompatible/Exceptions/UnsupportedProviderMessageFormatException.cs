namespace SkyCD.Plugin.Ai.OpenAiCompatible.Exceptions;

public sealed class UnsupportedProviderMessageFormatException() : AiProviderException("the provider returned an unsupported message format");
