using System;
using System.Collections.Generic;
using System.Linq;
using SkyCD.Plugin.Ai.Provider.Sources;
using SkyCD.Plugin.Ai.Provider.Sources.Custom;
using SkyCD.Plugin.Ai.Provider.Sources.Vllm;
using SkyCD.Plugin.Ai.Provider.Sources.LocalAI;
using SkyCD.Plugin.Ai.Provider.Sources.Jan;
using SkyCD.Plugin.Ai.Provider.Sources.KoboldCpp;
using SkyCD.Plugin.Ai.Provider.Sources.LlamaCpp;
using SkyCD.Plugin.Ai.Provider.Sources.Colibri;
using SkyCD.Plugin.Ai.Provider.Sources.Ollama;

namespace SkyCD.Plugin.Ai.Provider.Models;

/// <summary>Local OpenAI-compatible service presets and their shared endpoint conventions.</summary>
public static class AiProviderCatalog
{
    public const string EndpointPath = "/v1";

    private static IReadOnlyList<IAiProvider> Definitions { get; } =
    [
        new OllamaProvider(),
        new ColibriProvider(),
        new LlamaCppProvider(),
        new KoboldCppProvider(),
        new JanProvider(),
        new LocalAIProvider(),
        new VllmProvider(),
        new CustomProvider()
    ];

    public static IReadOnlyList<AiProviderChoice> Providers { get; } =
        Array.AsReadOnly(Definitions.Select(provider => new AiProviderChoice(
            Id: provider.Id,
            Name: provider.Name,
            Protocol: provider.DefaultProtocol,
            Address: provider.DefaultAddress,
            Port: provider.DefaultPort,
            DefaultModel: provider.DefaultModel,
            CanStartServer: provider.ServerCommand is not null,
            SuggestedModels: provider.SuggestedModels,
            ApiKeyHelpUrl: provider.ApiKeyHelpUrl,
            IconKey: provider.IconKey,
            Monogram: provider.Monogram)).ToArray());

    internal static IAiProvider? FindDefinition(AiProviderChoice? choice) =>
        Definitions.FirstOrDefault(provider => provider.Id == choice?.Id);

    public static AiProviderChoice Default => Providers[0];

    public static AiProviderChoice? Find(string? providerId) => Providers.FirstOrDefault(provider =>
        string.Equals(provider.Id, providerId, StringComparison.OrdinalIgnoreCase));

    public static string BuildEndpoint(AiProviderSettings settings) =>
        $"{settings.Protocol}://{settings.Address}:{settings.Port}{EndpointPath}";

    public static bool IsLoopback(AiProviderSettings settings) => settings.Address.ToLowerInvariant() switch
    {
        "localhost" or "127.0.0.1" or "::1" or "[::1]" => true,
        _ => false
    };

    /// <summary>Fixed, allowlisted commands used by the Start server action.</summary>
    public static (string Command, string Arguments)? ServerCommand(string providerId) =>
        FindDefinition(Find(providerId))?.ServerCommand;
}
