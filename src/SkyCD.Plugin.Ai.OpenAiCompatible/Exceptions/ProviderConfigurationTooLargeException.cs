namespace SkyCD.Plugin.Ai.OpenAiCompatible.Exceptions;

public sealed class ProviderConfigurationTooLargeException() : AiProviderException("configuration exceeds 64 KiB");
