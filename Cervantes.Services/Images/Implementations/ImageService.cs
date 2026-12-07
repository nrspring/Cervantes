using SkiaSharp;
using Cervantes.Services.Images.Interfaces;
using Cervantes.Services.Images.Models;

namespace Cervantes.Services.Images.Implementations;

/// <summary>Skia is Avalonia's own rasterizer, so this adds no imaging stack the app was not already carrying.</summary>
public class ImageService : IImageService
{
    public const int MaxDimension = 1000;

    private const int JpegQuality = 85;

    private static readonly SKSamplingOptions Sampling = new(SKFilterMode.Linear, SKMipmapMode.Linear);

    public PreparedImage PrepareForStorage(byte[] content)
    {
        using var stream = new MemoryStream(content);
        using var codec = SKCodec.Create(stream);

        // Judged by what is in the file, not by its name.
        if (codec is null || codec.EncodedFormat is not (SKEncodedImageFormat.Jpeg or SKEncodedImageFormat.Png))
            return PreparedImage.Refused("Only JPG and PNG images can be uploaded.");

        using var decoded = SKBitmap.Decode(codec);
        if (decoded is null)
            return PreparedImage.Refused("That image couldn't be read. The file may be damaged.");

        var isUpright = codec.EncodedOrigin is SKEncodedOrigin.TopLeft or SKEncodedOrigin.Default;
        var longest = Math.Max(decoded.Width, decoded.Height);

        // A JPEG that already fits is kept byte for byte: re-encoding would only cost quality.
        if (codec.EncodedFormat == SKEncodedImageFormat.Jpeg && isUpright && longest <= MaxDimension)
            return new PreparedImage(content);

        var upright = ApplyOrigin(decoded, codec.EncodedOrigin);
        try
        {
            var scale = Math.Min(1.0, (double)MaxDimension / longest);
            var width = Math.Max(1, (int)Math.Round(upright.Width * scale));
            var height = Math.Max(1, (int)Math.Round(upright.Height * scale));

            using var resized = upright.Resize(new SKImageInfo(width, height), Sampling);
            if (resized is null)
                return PreparedImage.Refused("That image couldn't be resized.");

            // JPEG has no transparency, so a see-through PNG is laid on white rather than turning black.
            using var flattened = new SKBitmap(new SKImageInfo(width, height, SKColorType.Rgba8888, SKAlphaType.Opaque));
            using (var canvas = new SKCanvas(flattened))
            {
                canvas.Clear(SKColors.White);
                canvas.DrawBitmap(resized, 0, 0);
            }

            using var image = SKImage.FromBitmap(flattened);
            using var encoded = image.Encode(SKEncodedImageFormat.Jpeg, JpegQuality);
            return encoded is null
                ? PreparedImage.Refused("That image couldn't be converted to JPG.")
                : new PreparedImage(encoded.ToArray());
        }
        finally
        {
            if (!ReferenceEquals(upright, decoded))
                upright.Dispose();
        }
    }

    /// <summary>
    /// Bakes the EXIF orientation into the pixels. Skia decodes the stored pixel grid as-is and leaves
    /// the orientation tag to the viewer, but re-encoding drops that tag, so a phone photo held sideways
    /// would come back from a resize lying on its side.
    /// </summary>
    private static SKBitmap ApplyOrigin(SKBitmap source, SKEncodedOrigin origin)
    {
        if (origin is SKEncodedOrigin.TopLeft or SKEncodedOrigin.Default)
            return source;

        // The four origins that map the source's rows onto the target's columns trade the two
        // dimensions, so the corrected bitmap is the original turned on its end.
        var swapsAxes = origin
            is SKEncodedOrigin.LeftTop
            or SKEncodedOrigin.RightTop
            or SKEncodedOrigin.RightBottom
            or SKEncodedOrigin.LeftBottom;

        var width = swapsAxes ? source.Height : source.Width;
        var height = swapsAxes ? source.Width : source.Height;

        var target = new SKBitmap(new SKImageInfo(width, height, source.ColorType, source.AlphaType));
        var matrix = OriginMatrix(origin, source.Width, source.Height);

        using var canvas = new SKCanvas(target);
        canvas.Concat(in matrix);
        canvas.DrawBitmap(source, 0, 0);
        canvas.Flush();

        return target;
    }

    /// <summary>
    /// Maps a source pixel to where it belongs in the corrected bitmap, for each of the eight EXIF
    /// orientations. <paramref name="width"/> and <paramref name="height"/> are the source's.
    /// </summary>
    private static SKMatrix OriginMatrix(SKEncodedOrigin origin, int width, int height) => origin switch
    {
        // Mirrored horizontally
        SKEncodedOrigin.TopRight => new SKMatrix(-1, 0, width, 0, 1, 0, 0, 0, 1),
        // Turned upside down
        SKEncodedOrigin.BottomRight => new SKMatrix(-1, 0, width, 0, -1, height, 0, 0, 1),
        // Mirrored vertically
        SKEncodedOrigin.BottomLeft => new SKMatrix(1, 0, 0, 0, -1, height, 0, 0, 1),
        // Mirrored about the leading diagonal
        SKEncodedOrigin.LeftTop => new SKMatrix(0, 1, 0, 1, 0, 0, 0, 0, 1),
        // Rotated a quarter turn clockwise
        SKEncodedOrigin.RightTop => new SKMatrix(0, -1, height, 1, 0, 0, 0, 0, 1),
        // Mirrored about the trailing diagonal
        SKEncodedOrigin.RightBottom => new SKMatrix(0, -1, height, -1, 0, width, 0, 0, 1),
        // Rotated a quarter turn anticlockwise
        SKEncodedOrigin.LeftBottom => new SKMatrix(0, 1, 0, -1, 0, width, 0, 0, 1),
        _ => SKMatrix.CreateIdentity()
    };
}
