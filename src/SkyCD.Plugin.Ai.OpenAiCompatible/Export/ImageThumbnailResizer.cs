using System;
using SkiaSharp;
using SkyCD.Plugin.Ai.OpenAiCompatible.Exceptions;
using SkyCD.Media.Imaging;

namespace SkyCD.Plugin.Ai.OpenAiCompatible.Export;

/// <summary>Bounds cached preview images before they are sent to a provider.</summary>
public static class ImageThumbnailResizer
{
    public const int MaximumDimension = 448;

    /// <summary>
    /// Returns the original bytes when the image already fits; otherwise a PNG re-encoded with its longest
    /// edge limited to <see cref="MaximumDimension"/> and its aspect ratio preserved.
    /// </summary>
    public static (string ContentType, byte[] Data) ResizeIfNeeded(byte[] data, string contentType)
    {
        ArgumentNullException.ThrowIfNull(data);
        if (data.Length == 0 || !contentType.StartsWith("image/", StringComparison.OrdinalIgnoreCase))
        {
            return (contentType, data);
        }

        using var bitmap = Decode(data);

        if (bitmap.Width <= MaximumDimension && bitmap.Height <= MaximumDimension)
        {
            return (contentType, data);
        }

        var (width, height) = CoverImageRenderer.ScaleTo(bitmap.Width, bitmap.Height, MaximumDimension);
        var targetInfo = new SKImageInfo(width, height, SKColorType.Bgra8888, SKAlphaType.Premul);
        using var surface = SKSurface.Create(targetInfo)
                            ?? throw new ResizedImageAllocationFailureException();
        surface.Canvas.Clear(SKColors.Transparent);
        surface.Canvas.Scale((float)width / bitmap.Width, (float)height / bitmap.Height);

        using var image = SKImage.FromBitmap(bitmap);
        using var paint = new SKPaint { IsAntialias = true };
        surface.Canvas.DrawImage(image, SKPoint.Empty,
            new SKSamplingOptions(SKFilterMode.Linear, SKMipmapMode.Linear), paint);

        using var snapshot = surface.Snapshot();
        using var encodedData = snapshot.Encode(SKEncodedImageFormat.Png, 100);
        var encoded = encodedData?.ToArray()
                      ?? throw new ResizedImageEncodingFailureException();
        return ("image/png", encoded);
    }

    private static SKBitmap Decode(byte[] data)
    {
        try
        {
            return SKBitmap.Decode(data)
                   ?? throw new CachedImageDecodeFailureException();
        }
        catch (ArgumentException)
        {
            throw new CachedImageDecodeFailureException();
        }
    }
}
