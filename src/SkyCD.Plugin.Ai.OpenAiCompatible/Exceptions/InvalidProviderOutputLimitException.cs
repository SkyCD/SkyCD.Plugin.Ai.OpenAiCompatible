namespace SkyCD.Plugin.Ai.OpenAiCompatible.Exceptions;

public sealed class InvalidProviderOutputLimitException() : AiProviderException("the output limit must be between 1 and 8000 characters");
