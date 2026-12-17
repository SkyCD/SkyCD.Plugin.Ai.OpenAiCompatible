using System;
using System.Collections.Concurrent;
using System.Globalization;
using System.IO;
using Avalonia.Data.Converters;
using Avalonia.Media.Imaging;
using SkyCD.Plugin.Ai.OpenAiCompatible.Models;

namespace SkyCD.Plugin.Ai.OpenAiCompatible.Views;

/// <summary>Loads a provider preset's packaged icon. A missing resource returns null so the monogram shows.</summary>
public sealed class AiProviderIconConverter : IValueConverter
{
    public static AiProviderIconConverter Instance { get; } = new();

    private readonly ConcurrentDictionary<string, Bitmap?> cache = new(StringComparer.Ordinal);

    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is not AiProviderChoice { IconKey: { Length: > 0 } key }) return null;
        var darkTheme = ProviderIconLoader.IsDarkTheme();
        return cache.GetOrAdd((darkTheme ? "dark:" : "light:") + key, _ => Load(key, darkTheme));
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException();

    private static Bitmap? Load(string iconKey, bool darkTheme)
    {
        try
        {
            using var resource = ProviderIconLoader.OpenPng(iconKey, darkTheme);
            if (resource is null) return null;
            return new Bitmap(resource);
        }
        catch (Exception exception) when (exception is IOException or ArgumentException or NotSupportedException
                                           or BadImageFormatException or InvalidOperationException)
        {
            return null;
        }
    }
}
