using System.Collections.Generic;
using SkyCD.Plugin.Ai.OpenAiCompatible.Models;

namespace SkyCD.Plugin.Ai.OpenAiCompatible.Sources.Cloud;

/// <summary>A cloud provider preset loaded from the embedded declarative catalog.</summary>
internal sealed class CloudProvider : IAiProvider
{
    public CloudProvider(string id, string name, string protocol, string address, int port, string basePath,
        string defaultModel, string apiKeyHelpUrl, string iconKey, string monogram, string? modelsPath,
        string apiKeyHeader, string apiKeyPrefix, IReadOnlyDictionary<string, string>? headers)
    {
        Id = id;
        Name = name;
        DefaultProtocol = protocol;
        DefaultAddress = address;
        DefaultPort = port;
        BasePath = basePath;
        DefaultModel = defaultModel;
        ApiKeyHelpUrl = apiKeyHelpUrl;
        IconKey = iconKey;
        Monogram = monogram;
        ModelsPath = modelsPath;
        ApiKeyHeader = apiKeyHeader;
        ApiKeyPrefix = apiKeyPrefix;
        Headers = headers;
    }

    public string Id { get; }
    public string Name { get; }
    public string DefaultProtocol { get; }
    public string DefaultAddress { get; }
    public int DefaultPort { get; }
    public string? DefaultModel { get; }
    public IReadOnlyList<string>? SuggestedModels => null;
    public string? ApiKeyHelpUrl { get; }
    public string? IconKey { get; }
    public string Monogram { get; }
    public AiProviderSection Section => AiProviderSection.CloudProviders;
    public string BasePath { get; }
    public bool DiscoverModelsDynamically => true;
    public string? ModelsPath { get; }
    public string ApiKeyHeader { get; }
    public string ApiKeyPrefix { get; }
    public IReadOnlyDictionary<string, string>? Headers { get; }
}
