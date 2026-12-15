namespace SkyCD.Plugin.Ai.OpenAiCompatible.Exceptions;

public sealed class ProviderGenerationDisabledException() : AiProviderException("generation is disabled; configure and save the AI provider in Options");
