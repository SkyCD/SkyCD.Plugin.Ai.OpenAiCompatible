using System;
using System.IO;
using Avalonia;
using Avalonia.Styling;
using SkyCD.Resource.Icons.LlmBackends;
using SkyCD.Resource.Icons.Lobe;

namespace SkyCD.Plugin.Ai.OpenAiCompatible.Views;

/// <summary>Resolves packaged icon keys to PNG streams for picker rows and AI target artwork.</summary>
internal static class ProviderIconLoader
{
    private const string BackendPrefix = "llm-backend:";
    private const string LobePrefix = "lobe:";

    public static Stream? OpenPng(string? iconKey, bool darkTheme)
    {
        if (string.IsNullOrWhiteSpace(iconKey))
        {
            return null;
        }

        if (iconKey.StartsWith(BackendPrefix, StringComparison.Ordinal))
        {
            return BackendIcons.OpenPng(iconKey[BackendPrefix.Length..], 16);
        }

        if (iconKey.StartsWith(LobePrefix, StringComparison.Ordinal))
        {
            return OpenLobePng(iconKey[LobePrefix.Length..], darkTheme);
        }

        return null;
    }

    public static bool IsDarkTheme() =>
        Application.Current?.ActualThemeVariant == ThemeVariant.Dark;

    private static Stream? OpenLobePng(string name, bool darkTheme)
    {
        var primary = $"png/{(darkTheme ? "dark" : "light")}/{name}.png";
        var fallback = $"png/{(darkTheme ? "light" : "dark")}/{name}.png";
        return LobeIcons.Open(primary) ?? LobeIcons.Open(fallback);
    }
}
