namespace SkyCD.Plugin.Ai.OpenAiCompatible.Exceptions;

public sealed class AiProviderUnreachableException(string detail) : AiProviderException($"the provider could not be reached ({detail})");
