namespace SkyCD.Plugin.Ai.OpenAiCompatible.Exceptions;

public sealed class InvalidProviderAddressException() : AiProviderException("enter a host name or address without a protocol, port or path");
