namespace SkyCD.Plugin.Ai.OpenAiCompatible.Exceptions;

public sealed class MissingProviderModelListException() : AiProviderException("the provider did not return a model list");
