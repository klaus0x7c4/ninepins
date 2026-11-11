using NinePins.Contracts;
using NinePins.Contracts.Validation;
using SkiaSharp;

namespace NinePins.Desktop.Infrastructure;

/// <summary>
/// imports club logos and player photos (ADR-0017): applies the EXIF orientation, downscales the longer
/// edge to at most <see cref="MaxEdge"/> pixels and re-encodes the picture, which drops all metadata
/// </summary>
public sealed class ImageImporter
{
    public const int MaxEdge = 1024;
    public const int MaxFileSizeMegabytes = 50;
    public const int MaxMegapixels = 100;
    public const int JpegQuality = 85;

    private const long MaxFileSize = MaxFileSizeMegabytes * 1024L * 1024L;
    private const long MaxPixels = MaxMegapixels * 1_000_000L;

    // high-quality downscaling; the decoder reduces large JPEGs first, so the factor stays small
    private static readonly SKSamplingOptions Sampling = new(SKCubicResampler.Mitchell);

    /// <summary>
    /// reads and converts an image file
    /// </summary>
    /// <param name="format">PNG for logos (transparency, sharp edges), JPEG for photos</param>
    /// <exception cref="DomainValidationException"><see cref="ValidationError.ImageTooLarge"/>,
    /// <see cref="ValidationError.ImageUnreadable"/></exception>
    /// <exception cref="IOException">the file cannot be read</exception>
    public Image Import(Stream file, ImageFormat format)
    {
        ArgumentNullException.ThrowIfNull(file);

        using var data = SKData.CreateCopy(ReadLimited(file));
        using var codec = SKCodec.Create(data) ?? throw new DomainValidationException(ValidationError.ImageUnreadable);

        var size = codec.Info.Size;
        var longEdge = Math.Max(size.Width, size.Height);
        if (longEdge <= 0)
        {
            throw new DomainValidationException(ValidationError.ImageUnreadable);
        }

        // decode a large JPEG at a reduced size (1/2, 1/4, 1/8) that is still at least twice the target
        var decodeSize = codec.GetScaledDimensions(Math.Min(1f, 2f * MaxEdge / longEdge));
        if ((long)decodeSize.Width * decodeSize.Height > MaxPixels)
        {
            throw TooLarge();
        }

        var decodeInfo = new SKImageInfo(decodeSize.Width, decodeSize.Height, SKColorType.Rgba8888, SKAlphaType.Premul);
        using var decoded = SKBitmap.Decode(codec, decodeInfo) ?? throw new DomainValidationException(ValidationError.ImageUnreadable);
        using var source = SKImage.FromBitmap(decoded);

        var scale = Math.Min(1.0, (double)MaxEdge / Math.Max(decoded.Width, decoded.Height));
        var width = Math.Max(1, (int)Math.Round(decoded.Width * scale));
        var height = Math.Max(1, (int)Math.Round(decoded.Height * scale));

        using var result = Draw(source, width, height, codec.EncodedOrigin, opaque: format == ImageFormat.Jpeg);
        using var encoded = result.Encode(
            format == ImageFormat.Png ? SKEncodedImageFormat.Png : SKEncodedImageFormat.Jpeg,
            format == ImageFormat.Png ? 100 : JpegQuality)
            ?? throw new DomainValidationException(ValidationError.ImageUnreadable);

        return new Image(encoded.ToArray(), format);
    }

    private static byte[] ReadLimited(Stream file)
    {
        if (file.CanSeek && file.Length - file.Position > MaxFileSize)
        {
            throw TooLarge();
        }

        using var buffer = new MemoryStream();
        var chunk = new byte[81920];
        int read;
        while ((read = file.Read(chunk, 0, chunk.Length)) > 0)
        {
            if (buffer.Length + read > MaxFileSize)
            {
                throw TooLarge();
            }
            buffer.Write(chunk, 0, read);
        }
        return buffer.ToArray();
    }

    /// <summary>
    /// draws <paramref name="source"/> scaled to <paramref name="width"/> × <paramref name="height"/> and turned
    /// upright according to the EXIF orientation (width and height are swapped for a turned picture)
    /// </summary>
    /// <param name="opaque">JPEG has no transparency: transparent areas become white instead of black</param>
    private static SKImage Draw(SKImage source, int width, int height, SKEncodedOrigin origin, bool opaque)
    {
        var turned = origin is SKEncodedOrigin.LeftTop or SKEncodedOrigin.RightTop
            or SKEncodedOrigin.RightBottom or SKEncodedOrigin.LeftBottom;
        var targetWidth = turned ? height : width;
        var targetHeight = turned ? width : height;

        var info = new SKImageInfo(targetWidth, targetHeight, SKColorType.Rgba8888, opaque ? SKAlphaType.Opaque : SKAlphaType.Premul);
        using var surface = SKSurface.Create(info) ?? throw new DomainValidationException(ValidationError.ImageUnreadable);
        var canvas = surface.Canvas;
        canvas.Clear(opaque ? SKColors.White : SKColors.Transparent);

        // the transformations map the scaled picture (width × height) into the target, the last call is applied first
        switch (origin)
        {
            case SKEncodedOrigin.TopRight: // mirrored horizontally
                canvas.Translate(targetWidth, 0);
                canvas.Scale(-1, 1);
                break;
            case SKEncodedOrigin.BottomRight: // turned by 180°
                canvas.Translate(targetWidth, targetHeight);
                canvas.RotateDegrees(180);
                break;
            case SKEncodedOrigin.BottomLeft: // mirrored vertically
                canvas.Translate(0, targetHeight);
                canvas.Scale(1, -1);
                break;
            case SKEncodedOrigin.LeftTop: // transposed
                canvas.RotateDegrees(90);
                canvas.Scale(1, -1);
                break;
            case SKEncodedOrigin.RightTop: // turned by 90° clockwise
                canvas.Translate(targetWidth, 0);
                canvas.RotateDegrees(90);
                break;
            case SKEncodedOrigin.RightBottom: // transversed
                canvas.Translate(targetWidth, targetHeight);
                canvas.Scale(-1, -1);
                canvas.RotateDegrees(90);
                canvas.Scale(1, -1);
                break;
            case SKEncodedOrigin.LeftBottom: // turned by 90° counterclockwise
                canvas.Translate(0, targetHeight);
                canvas.RotateDegrees(-90);
                break;
        }

        canvas.DrawImage(source, new SKRect(0, 0, width, height), Sampling);
        canvas.Flush();
        return surface.Snapshot();
    }

    private static DomainValidationException TooLarge() =>
        new(ValidationError.ImageTooLarge, MaxFileSizeMegabytes, MaxMegapixels);
}
