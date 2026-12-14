namespace SkyCD.Plugin.Ai.OpenAiCompatible.Exceptions;

public sealed class MissingProviderChoicesException() : AiProviderException("the provider returned no choices; verify the model and endpoint");
