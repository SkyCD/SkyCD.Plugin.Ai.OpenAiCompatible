namespace SkyCD.Plugin.Ai.OpenAiCompatible.Exceptions;

public sealed class EmptyProviderGeneratedTextException() : AiProviderException("the provider returned empty generated text");
