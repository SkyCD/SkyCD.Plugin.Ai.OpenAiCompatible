using System;

namespace SkyCD.Plugin.Ai.OpenAiCompatible.Exceptions;

public abstract class AiProviderException(string reason) : InvalidOperationException($"AI provider unavailable: {reason}");
