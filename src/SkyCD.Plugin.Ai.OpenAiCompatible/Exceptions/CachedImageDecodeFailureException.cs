namespace SkyCD.Plugin.Ai.OpenAiCompatible.Exceptions;

public sealed class CachedImageDecodeFailureException() : AiProviderException("a cached image preview could not be decoded");
