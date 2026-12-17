using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace SkyCD.Plugin.Ai.OpenAiCompatible.Sources.Cloud;

/// <summary>
/// Loads cloud provider presets from the embedded declarative catalog. The JSON file is the single
/// place to add or remove cloud providers; no UI code knows individual cloud services.
/// </summary>
internal static class CloudProviderCatalog
{
    internal const string ResourceName =
        "SkyCD.Plugin.Ai.OpenAiCompatible.Sources.Cloud.cloud-providers.json";

    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true
    };

    private static readonly HashSet<string> ReservedHeaders = new(StringComparer.OrdinalIgnoreCase)
    {
        "Accept", "Authorization", "Content-Length", "Content-Type", "Host"
    };

    private static readonly Regex IdentifierPattern = new("^[a-z0-9]+(?:-[a-z0-9]+)*$", RegexOptions.CultureInvariant);
    private static readonly Regex IconPattern = new("^[a-z0-9]+(?:-[a-z0-9]+)*$", RegexOptions.CultureInvariant);
    private static readonly Regex MonogramPattern = new("^[A-Za-z]{1,3}$", RegexOptions.CultureInvariant);
    private static readonly Regex HeaderNamePattern = new("^[A-Za-z0-9-]+$", RegexOptions.CultureInvariant);

    private static readonly Lazy<IReadOnlyList<IAiProvider>> Loaded = new(LoadCatalog);

    public static IReadOnlyList<IAiProvider> Providers => Loaded.Value;

    private static IReadOnlyList<IAiProvider> LoadCatalog()
    {
        using var stream = typeof(CloudProviderCatalog).Assembly.GetManifestResourceStream(ResourceName)
            ?? throw Invalid($"embedded resource '{ResourceName}' was not found.");
        CatalogFile? catalog;
        try
        {
            catalog = JsonSerializer.Deserialize<CatalogFile>(stream, SerializerOptions);
        }
        catch (JsonException exception)
        {
            throw new InvalidOperationException("Cloud provider catalog is not valid JSON.", exception);
        }

        if (catalog?.SchemaVersion != 1)
        {
            throw Invalid($"unsupported schemaVersion '{catalog?.SchemaVersion}'.");
        }

        if (catalog.Providers is null)
        {
            throw Invalid("providers must be an array.");
        }

        var identifiers = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var providers = new List<IAiProvider>(catalog.Providers.Length);
        for (var index = 0; index < catalog.Providers.Length; index++)
        {
            providers.Add(Create(catalog.Providers[index], index, identifiers));
        }

        return providers.AsReadOnly();
    }

    private static IAiProvider Create(ProviderEntry? entry, int index, HashSet<string> identifiers)
    {
        var label = $"providers[{index}]";
        if (entry is null)
        {
            throw Invalid($"{label} must be an object.");
        }

        var id = RequireText(entry.Id, $"{label}.id", 50);
        if (!IdentifierPattern.IsMatch(id))
        {
            throw Invalid($"{label}.id '{id}' must use lowercase letters, digits and single hyphens.");
        }

        if (!identifiers.Add(id))
        {
            throw Invalid($"{label}.id '{id}' is duplicated.");
        }

        var name = RequireText(entry.Name, $"{label}.name", 100);
        var protocol = string.IsNullOrWhiteSpace(entry.Protocol) ? "https" : entry.Protocol.Trim();
        if (protocol != "https")
        {
            throw Invalid($"{label}.protocol must be 'https' for cloud providers.");
        }

        var address = RequireText(entry.Address, $"{label}.address", 253);
        if (address.IndexOfAny(['/', '\\', ':', ' ', '\t']) >= 0 || address.StartsWith('.') || address.EndsWith('.'))
        {
            throw Invalid($"{label}.address must be a host name without protocol, port or path.");
        }

        var port = entry.Port ?? 443;
        if (port is < 1 or > 65535 or 80)
        {
            throw Invalid($"{label}.port must be a valid HTTPS port between 1 and 65535, excluding 80.");
        }

        var basePath = NormalizePath(RequireText(entry.BasePath, $"{label}.basePath", 200), $"{label}.basePath");
        var defaultModel = RequireText(entry.DefaultModel, $"{label}.defaultModel", 256);
        var apiKeyHelpUrl = RequireText(entry.ApiKeyHelpUrl, $"{label}.apiKeyHelpUrl", 2048);
        if (!Uri.TryCreate(apiKeyHelpUrl, UriKind.Absolute, out var helpUri) ||
            (helpUri.Scheme != Uri.UriSchemeHttp && helpUri.Scheme != Uri.UriSchemeHttps))
        {
            throw Invalid($"{label}.apiKeyHelpUrl must be an absolute HTTP or HTTPS URL.");
        }

        var icon = RequireText(entry.Icon, $"{label}.icon", 100);
        if (!IconPattern.IsMatch(icon))
        {
            throw Invalid($"{label}.icon '{icon}' must be a Lobe Icons asset name without extension.");
        }

        var monogram = RequireText(entry.Monogram, $"{label}.monogram", 3);
        if (!MonogramPattern.IsMatch(monogram))
        {
            throw Invalid($"{label}.monogram must contain one to three letters.");
        }

        var modelsPath = string.IsNullOrWhiteSpace(entry.ModelsPath)
            ? null
            : NormalizePath(RequireText(entry.ModelsPath, $"{label}.modelsPath", 200), $"{label}.modelsPath");
        var apiKeyHeader = string.IsNullOrWhiteSpace(entry.ApiKeyHeader)
            ? "Authorization"
            : entry.ApiKeyHeader.Trim();
        if (!HeaderNamePattern.IsMatch(apiKeyHeader) || apiKeyHeader.Length > 64)
        {
            throw Invalid($"{label}.apiKeyHeader must be a valid HTTP header name.");
        }

        var apiKeyPrefix = entry.ApiKeyPrefix ?? "Bearer ";
        if (apiKeyPrefix.Length > 32 || apiKeyPrefix.IndexOfAny(['\r', '\n', '\0']) >= 0)
        {
            throw Invalid($"{label}.apiKeyPrefix must be a short single-line value prefix.");
        }

        var headers = ParseHeaders(entry.Headers, apiKeyHeader, $"{label}.headers");
        return new CloudProvider(id, name, protocol, address, port, basePath, defaultModel, apiKeyHelpUrl,
            "lobe:" + icon, monogram, modelsPath, apiKeyHeader, apiKeyPrefix, headers);
    }

    private static IReadOnlyDictionary<string, string>? ParseHeaders(
        Dictionary<string, string>? source, string apiKeyHeader, string label)
    {
        if (source is null || source.Count == 0)
        {
            return null;
        }

        if (source.Count > 16)
        {
            throw Invalid($"{label} may contain at most 16 headers.");
        }

        var headers = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var pair in source)
        {
            if (string.IsNullOrWhiteSpace(pair.Key) || !HeaderNamePattern.IsMatch(pair.Key) || pair.Key.Length > 64)
            {
                throw Invalid($"{label} contains an invalid header name '{pair.Key}'.");
            }

            if (ReservedHeaders.Contains(pair.Key) ||
                string.Equals(pair.Key, apiKeyHeader, StringComparison.OrdinalIgnoreCase))
            {
                throw Invalid($"{label} cannot override reserved header '{pair.Key}'.");
            }

            if (pair.Value is null || pair.Value.Length > 512 || pair.Value.IndexOfAny(['\r', '\n', '\0']) >= 0)
            {
                throw Invalid($"{label} contains an invalid value for header '{pair.Key}'.");
            }

            headers[pair.Key] = pair.Value;
        }

        return headers;
    }

    private static string NormalizePath(string value, string field)
    {
        if (!value.StartsWith('/'))
        {
            throw Invalid($"{field} must start with '/'.");
        }

        if (value.IndexOfAny(['\\', '?', '#', ' ', '\t']) >= 0 || value.Contains("..", StringComparison.Ordinal))
        {
            throw Invalid($"{field} must be a plain absolute path.");
        }

        var normalized = value.Length > 1 ? value.TrimEnd('/') : string.Empty;
        return normalized.Length > 0
            ? normalized
            : throw Invalid($"{field} cannot be the site root.");
    }

    private static string RequireText(string? value, string field, int maximumLength)
    {
        var text = value?.Trim();
        return string.IsNullOrEmpty(text) || text.Length > maximumLength
            ? throw Invalid($"{field} must contain between 1 and {maximumLength} characters.")
            : text;
    }

    private static InvalidOperationException Invalid(string detail) =>
        new($"Cloud provider catalog is invalid: {detail}");

    private sealed class CatalogFile
    {
        public int SchemaVersion { get; set; }

        public ProviderEntry[]? Providers { get; set; }
    }

    private sealed class ProviderEntry
    {
        public string? Id { get; set; }

        public string? Name { get; set; }

        public string? Protocol { get; set; }

        public string? Address { get; set; }

        public int? Port { get; set; }

        public string? BasePath { get; set; }

        public string? DefaultModel { get; set; }

        public string? ApiKeyHelpUrl { get; set; }

        public string? Icon { get; set; }

        public string? Monogram { get; set; }

        public string? ModelsPath { get; set; }

        public string? ApiKeyHeader { get; set; }

        public string? ApiKeyPrefix { get; set; }

        public Dictionary<string, string>? Headers { get; set; }
    }
}
