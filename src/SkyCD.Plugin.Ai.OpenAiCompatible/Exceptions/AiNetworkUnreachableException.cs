using System;

using SkyCD.SDK.ArtificialIntelligence.Exceptions;

namespace SkyCD.Plugin.Ai.OpenAiCompatible.Exceptions;

/// <summary>The AI service could not be reached.</summary>
public sealed class AiNetworkUnreachableException(Exception? inner = null)
    : AiGenerationException("The AI service could not be reached.", inner);
