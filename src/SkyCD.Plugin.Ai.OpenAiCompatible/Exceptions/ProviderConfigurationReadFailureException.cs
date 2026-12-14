namespace SkyCD.Plugin.Ai.OpenAiCompatible.Exceptions;

public sealed class ProviderConfigurationReadFailureException(string exceptionType) : AiProviderException($"configuration cannot be read: {exceptionType}");
