using System;
using SkyCD.Plugin.Ai.OpenAiCompatible.Exceptions;
using SkyCD.Plugin.Ai.OpenAiCompatible.Models;

namespace SkyCD.Plugin.Ai.OpenAiCompatible.Configuration;

/// <summary>Validates provider settings before they are persisted or used for a request.</summary>
public static class AiProviderSettingsValidator
{
    public static void Validate(AiProviderSettings settings, bool requireEnabled)
    {
        ArgumentNullException.ThrowIfNull(settings);
        if (requireEnabled && !settings.Enabled)
        {
            throw new ProviderGenerationDisabledException();
        }

        if (AiProviderCatalog.Find(settings.ProviderId) is null)
        {
            throw new UnsupportedAiProviderException();
        }

        if (settings.Protocol is not ("http" or "https"))
        {
            throw new InvalidProviderProtocolException();
        }

        if (GetAddressError(settings.Address) is not null)
        {
            throw new InvalidProviderAddressException();
        }

        if (settings.Port is < 1 or > 65535)
        {
            throw new InvalidProviderPortException();
        }

        if (settings.ApiKey is null || settings.ApiKey.Length > 8192)
        {
            throw new InvalidProviderApiKeyException();
        }

        if (string.IsNullOrWhiteSpace(settings.Model) || settings.Model.Length > 256)
        {
            throw new MissingAiModelException();
        }

        if (settings.MaxOutputCharacters is < 1 or > 8000)
        {
            throw new InvalidProviderOutputLimitException();
        }

        if (settings.TimeoutSeconds is < 5 or > 300)
        {
            throw new InvalidProviderTimeoutException();
        }

        if (settings.Protocol == "https" && settings.Port == 80)
        {
            throw new InvalidHttpsPortException();
        }
    }

    internal static string? GetAddressError(string address) =>
        string.IsNullOrWhiteSpace(address) || address.Length > 253 ||
            address.IndexOfAny(['/', '\\', ':', ' ', '\t']) >= 0 ||
            address.StartsWith('.') || address.EndsWith('.')
            ? "enter a host name or address without a protocol, port or path"
            : null;
}
