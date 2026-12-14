namespace SkyCD.Plugin.Ai.OpenAiCompatible.Exceptions;

public sealed class InvalidProviderProtocolException() : AiProviderException("the protocol must be http or https");
