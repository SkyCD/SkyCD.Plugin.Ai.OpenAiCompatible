namespace SkyCD.Plugin.Ai.OpenAiCompatible.Exceptions;

public sealed class InvalidProviderPortException() : AiProviderException("the port must be between 1 and 65535");
