using System.Collections.Generic;
using SkyCD.Plugin.Ai.OpenAiCompatible.Models;

namespace SkyCD.Plugin.Ai.OpenAiCompatible.Sources.Custom;

[AiProviderRegistration(80)]
internal sealed class CustomProvider : IAiProvider
{
    public string Id => "custom";
    public string Name => "Custom local OpenAI-compatible";
    public string DefaultProtocol => "http";
    public string DefaultAddress => "127.0.0.1";
    public int DefaultPort => 8000;
    public string? DefaultModel => null;
    public IReadOnlyList<string>? SuggestedModels => null;
    public string? ApiKeyHelpUrl => null;
    public string? IconKey => null;
    public string Monogram => "AI";
    public AiProviderSection Section => AiProviderSection.Others;
}
