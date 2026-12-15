using System;
using System.Collections.Generic;
using System.Linq;
using SkyCD.Plugin.Ai.OpenAiCompatible.Sources;

namespace SkyCD.Plugin.Ai.OpenAiCompatible.Models;

/// <summary>Local OpenAI-compatible service presets and their shared endpoint conventions.</summary>
public static class AiProviderCatalog
{
    public const string EndpointPath = "/v1";

    public static IReadOnlyList<AiProviderChoice> Providers { get; } =
        Array.AsReadOnly(AiProviderContainer.Providers.Select(provider => new AiProviderChoice(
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
        AiProviderContainer.Providers.FirstOrDefault(provider => provider.Id == choice?.Id);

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
