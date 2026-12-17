using System;
using System.Collections.Generic;
using System.Linq;
using SkyCD.Plugin.Ai.OpenAiCompatible.Sources;
using SkyCD.Plugin.Ai.OpenAiCompatible.Sources.Cloud;

namespace SkyCD.Plugin.Ai.OpenAiCompatible.Models;

/// <summary>Local, cloud and custom OpenAI-compatible service presets and their endpoint conventions.</summary>
public static class AiProviderCatalog
{
    public const string EndpointPath = "/v1";

    private static readonly IAiProvider[] Definitions = BuildDefinitions();

    private static readonly AiProviderChoice[] ProviderChoices =
        Definitions.Select(ToChoice).ToArray();

    public static IReadOnlyList<AiProviderChoice> Providers { get; } = Array.AsReadOnly(ProviderChoices);

    private static IAiProvider[] BuildDefinitions()
    {
        var providers = AiProviderContainer.Providers;
        var all = providers.Where(provider => provider.Section == AiProviderSection.LocalServers)
            .Concat(CloudProviderCatalog.Providers)
            .Concat(providers.Where(provider => provider.Section == AiProviderSection.Others))
            .ToArray();
        var duplicate = all.GroupBy(provider => provider.Id, StringComparer.OrdinalIgnoreCase)
            .FirstOrDefault(group => group.Count() > 1);
        return duplicate is null
            ? all
            : throw new InvalidOperationException($"Duplicate AI provider id '{duplicate.Key}'.");
    }

    private static AiProviderChoice ToChoice(IAiProvider provider) => new(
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
        Monogram: provider.Monogram,
        Section: provider.Section,
        BasePath: provider.BasePath,
        DiscoverModelsDynamically: provider.DiscoverModelsDynamically,
        ModelsPath: provider.ModelsPath,
        ApiKeyHeader: provider.ApiKeyHeader,
        ApiKeyPrefix: provider.ApiKeyPrefix,
        Headers: provider.Headers);

    internal static IAiProvider? FindDefinition(AiProviderChoice? choice) =>
        choice is null
            ? null
            : Definitions.FirstOrDefault(provider =>
                string.Equals(provider.Id, choice.Id, StringComparison.OrdinalIgnoreCase));

    public static AiProviderChoice Default => Providers[0];

    public static AiProviderChoice? Find(string? providerId) => Providers.FirstOrDefault(provider =>
        string.Equals(provider.Id, providerId, StringComparison.OrdinalIgnoreCase));

    public static string BuildEndpoint(AiProviderSettings settings)
    {
        var provider = Find(settings.ProviderId);
        return $"{settings.Protocol}://{settings.Address}:{settings.Port}{NormalizePath(provider?.BasePath ?? EndpointPath)}";
    }

    public static string BuildModelsEndpoint(AiProviderSettings settings)
    {
        var provider = Find(settings.ProviderId);
        var basePath = NormalizePath(provider?.BasePath ?? EndpointPath);
        var modelsPath = string.IsNullOrWhiteSpace(provider?.ModelsPath)
            ? basePath + "/models"
            : NormalizePath(provider.ModelsPath);
        return $"{settings.Protocol}://{settings.Address}:{settings.Port}{modelsPath}";
    }

    internal static string NormalizePath(string? path)
    {
        var value = path?.Trim() ?? string.Empty;
        if (value.Length == 0)
        {
            return string.Empty;
        }

        if (!value.StartsWith('/'))
        {
            value = "/" + value;
        }

        return value.Length > 1 ? value.TrimEnd('/') : string.Empty;
    }

    public static bool IsLoopback(AiProviderSettings settings) => settings.Address.ToLowerInvariant() switch
    {
        "localhost" or "127.0.0.1" or "::1" or "[::1]" => true,
        _ => false
    };

    /// <summary>Fixed, allowlisted commands used by the Start server action.</summary>
    public static (string Command, string Arguments)? ServerCommand(string providerId) =>
        FindDefinition(Find(providerId))?.ServerCommand;
}
