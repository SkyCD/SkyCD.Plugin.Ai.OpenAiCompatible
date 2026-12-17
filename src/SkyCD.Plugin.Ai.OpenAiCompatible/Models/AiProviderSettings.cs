using System.Collections.Generic;

namespace SkyCD.Plugin.Ai.OpenAiCompatible.Models;

/// <summary>Section of the provider picker a preset belongs to.</summary>
public enum AiProviderSection
{
    LocalServers,
    CloudProviders,
    Others
}

/// <summary>One provider preset offered by the AI provider plugin.</summary>
/// <param name="Id">Stable provider identifier.</param>
/// <param name="Name">User-facing provider name.</param>
/// <param name="Protocol">Default connection protocol, <c>http</c> or <c>https</c>.</param>
/// <param name="Address">Default host name or address.</param>
/// <param name="Port">Default TCP port.</param>
/// <param name="DefaultModel">Model suggested when the provider is first selected.</param>
/// <param name="CanStartServer">Whether the plugin can start a local provider server.</param>
/// <param name="SuggestedModels">Models to offer when this provider is selected.</param>
/// <param name="ApiKeyHelpUrl">
/// Page that explains authentication and how to obtain an API key for this provider;
/// <c>null</c> when the provider has no key concept.
/// </param>
/// <param name="IconKey">
/// Packaged icon key (<c>llm-backend:</c> prefix) resolved by the plugin page;
/// empty when the preset has no artwork and the page draws <paramref name="Monogram"/>.
/// </param>
/// <param name="Monogram">One to three letters drawn when <paramref name="IconKey"/> does not load.</param>
/// <param name="Section">Picker section the preset is grouped under.</param>
/// <param name="BasePath">API path prefix appended to the origin for chat completions and default model listing.</param>
/// <param name="DiscoverModelsDynamically">Whether the model list is loaded from the provider instead of suggested statically.</param>
/// <param name="ModelsPath">Optional absolute path overriding the default <c>{BasePath}/models</c> model list path.</param>
/// <param name="ApiKeyHeader">HTTP header used to send the API key.</param>
/// <param name="ApiKeyPrefix">Value prefix placed before the API key in <paramref name="ApiKeyHeader"/>.</param>
/// <param name="Headers">Additional static request headers required by the provider.</param>
public sealed record AiProviderChoice(string Id, string Name, string Protocol, string Address, int Port,
    string? DefaultModel, bool CanStartServer, IReadOnlyList<string>? SuggestedModels = null,
    string? ApiKeyHelpUrl = null, string? IconKey = null, string Monogram = "",
    AiProviderSection Section = AiProviderSection.LocalServers,
    string BasePath = AiProviderCatalog.EndpointPath,
    bool DiscoverModelsDynamically = false,
    string? ModelsPath = null,
    string ApiKeyHeader = "Authorization",
    string ApiKeyPrefix = "Bearer ",
    IReadOnlyDictionary<string, string>? Headers = null);

/// <summary>Persisted provider connection and generation settings.</summary>
public sealed record AiProviderSettings
{
    /// <summary>Selected provider preset id.</summary>
    public string ProviderId { get; init; } = "ollama";

    /// <summary>Connection protocol, <c>http</c> or <c>https</c>.</summary>
    public string Protocol { get; init; } = "http";

    /// <summary>Host name or address without scheme, port or path.</summary>
    public string Address { get; init; } = "127.0.0.1";

    /// <summary>TCP port of the OpenAI-compatible endpoint.</summary>
    public int Port { get; init; } = 11434;

    /// <summary>Optional bearer token; empty for unauthenticated local providers.</summary>
    public string ApiKey { get; init; } = string.Empty;

    /// <summary>Model identifier sent with each request.</summary>
    public string Model { get; init; } = "llama3.2";

    /// <summary>Whether cached images larger than 448 × 448 are downscaled before sending.</summary>
    public bool ResizeLargeImages { get; init; } = true;

    /// <summary>Whether generation is allowed; saving from the configuration page enables it.</summary>
    public bool Enabled { get; init; }

    /// <summary>Maximum response length in characters.</summary>
    public int MaxOutputCharacters { get; init; } = 2000;

    /// <summary>HTTP request timeout in seconds.</summary>
    public int TimeoutSeconds { get; init; } = 90;
}

/// <summary>Outcome of a provider connection check, including the models reported by the provider.</summary>
public sealed record AiProviderConnectionResult(bool IsConnected, string Message,
    IReadOnlyList<string> Models)
{
    internal Exceptions.AiProviderException? Failure { get; init; }
}
