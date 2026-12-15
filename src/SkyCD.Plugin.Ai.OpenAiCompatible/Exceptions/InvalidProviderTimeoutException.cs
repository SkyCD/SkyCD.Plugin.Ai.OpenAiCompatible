namespace SkyCD.Plugin.Ai.OpenAiCompatible.Exceptions;

public sealed class InvalidProviderTimeoutException() : AiProviderException("the timeout must be between 5 and 300 seconds");
