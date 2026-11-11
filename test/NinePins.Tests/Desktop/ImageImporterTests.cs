using NinePins.Contracts;
using NinePins.Contracts.Validation;
using NinePins.Desktop.Infrastructure;
using SkiaSharp;

namespace NinePins.Tests.Desktop;

public class ImageImporterTests
{
    private readonly ImageImporter _importer = new();

    [Fact]
    public void Import_LargePicture_LongerEdgeDownscaledAspectRatioKept()
    {
        var file = Encode(CreatePicture(2048, 1024, SKColors.Red, SKColors.Blue), SKEncodedImageFormat.Png);

        var image = Import(file, ImageFormat.Png);

        Assert.Equal(ImageFormat.Png, image.Format);
        Assert.Equal((1024, 512), Size(image));
    }

    [Fact]
    public void Import_SmallPicture_NotEnlarged()
    {
        var file = Encode(CreatePicture(100, 50, SKColors.Red, SKColors.Blue), SKEncodedImageFormat.Png);

        Assert.Equal((100, 50), Size(Import(file, ImageFormat.Png)));
    }

    [Fact]
    public void Import_LargeJpegAsPhoto_JpegDownscaled()
    {
        var file = Encode(CreatePicture(4000, 3000, SKColors.Red, SKColors.Blue), SKEncodedImageFormat.Jpeg);

        var image = Import(file, ImageFormat.Jpeg);

        Assert.Equal(ImageFormat.Jpeg, image.Format);
        Assert.Equal((1024, 768), Size(image));
    }

    [Theory]
    [InlineData(1, 20, 10, "red-left")]
    [InlineData(3, 20, 10, "red-right")]
    [InlineData(6, 10, 20, "red-top")]
    [InlineData(8, 10, 20, "red-bottom")]
    public void Import_ExifOrientation_TurnedUpright(int orientation, int width, int height, string expected)
    {
        // stored 20 × 10 with the left half red; the camera was turned, the EXIF flag tells how
        var file = WithExifOrientation(Encode(CreatePicture(20, 10, SKColors.Red, SKColors.Blue), SKEncodedImageFormat.Jpeg), orientation);

        var image = Import(file, ImageFormat.Png);

        using var bitmap = SKBitmap.Decode(image.Content.ToArray());
        Assert.Equal((width, height), (bitmap.Width, bitmap.Height));
        var redCorner = expected switch
        {
            "red-left" => bitmap.GetPixel(1, height / 2),
            "red-right" => bitmap.GetPixel(width - 2, height / 2),
            "red-top" => bitmap.GetPixel(width / 2, 1),
            _ => bitmap.GetPixel(width / 2, height - 2),
        };
        Assert.True(redCorner.Red > 200 && redCorner.Blue < 60, $"expected red, was {redCorner}");
    }

    [Fact]
    public void Import_JpegWithExif_MetadataDropped()
    {
        var file = WithExifOrientation(Encode(CreatePicture(20, 10, SKColors.Red, SKColors.Blue), SKEncodedImageFormat.Jpeg), 1);

        var content = Import(file, ImageFormat.Jpeg).Content.ToArray();

        Assert.Equal(-1, content.AsSpan().IndexOf("Exif"u8));
    }

    [Fact]
    public void Import_TransparentPictureAsJpeg_WhiteBackground()
    {
        var file = Encode(CreatePicture(20, 10, SKColors.Transparent, SKColors.Transparent), SKEncodedImageFormat.Png);

        using var bitmap = SKBitmap.Decode(Import(file, ImageFormat.Jpeg).Content.ToArray());

        var pixel = bitmap.GetPixel(5, 5);
        Assert.True(pixel.Red > 245 && pixel.Green > 245 && pixel.Blue > 245, $"expected white, was {pixel}");
    }

    [Fact]
    public void Import_TransparentPictureAsPng_TransparencyKept()
    {
        var file = Encode(CreatePicture(20, 10, SKColors.Transparent, SKColors.Blue), SKEncodedImageFormat.Png);

        using var bitmap = SKBitmap.Decode(Import(file, ImageFormat.Png).Content.ToArray());

        Assert.Equal(0, bitmap.GetPixel(2, 5).Alpha);
    }

    [Fact]
    public void Import_NoPicture_ThrowsImageUnreadable()
    {
        var exception = Assert.Throws<DomainValidationException>(() => Import("kein Bild"u8.ToArray(), ImageFormat.Png));

        Assert.Equal(ValidationError.ImageUnreadable, exception.Error);
    }

    [Fact]
    public void Import_FileTooLarge_ThrowsImageTooLargeBeforeReading()
    {
        using var file = new HugeStream(ImageImporter.MaxFileSizeMegabytes * 1024L * 1024L + 1);

        var exception = Assert.Throws<DomainValidationException>(() => _importer.Import(file, ImageFormat.Png));

        Assert.Equal(ValidationError.ImageTooLarge, exception.Error);
        Assert.Equal([ImageImporter.MaxFileSizeMegabytes, ImageImporter.MaxMegapixels], exception.Arguments);
    }

    private Image Import(byte[] file, ImageFormat format)
    {
        using var stream = new MemoryStream(file);
        return _importer.Import(stream, format);
    }

    private static (int Width, int Height) Size(Image image)
    {
        using var codec = SKCodec.Create(SKData.CreateCopy(image.Content.ToArray()));
        return (codec.Info.Width, codec.Info.Height);
    }

    /// <summary>
    /// left half <paramref name="left"/>, right half <paramref name="right"/>
    /// </summary>
    private static SKBitmap CreatePicture(int width, int height, SKColor left, SKColor right)
    {
        var bitmap = new SKBitmap(new SKImageInfo(width, height, SKColorType.Rgba8888, SKAlphaType.Premul));
        using var canvas = new SKCanvas(bitmap);
        canvas.Clear(SKColors.Transparent);
        using var paint = new SKPaint();
        paint.Color = left;
        canvas.DrawRect(0, 0, width / 2f, height, paint);
        paint.Color = right;
        canvas.DrawRect(width / 2f, 0, width / 2f, height, paint);
        return bitmap;
    }

    private static byte[] Encode(SKBitmap bitmap, SKEncodedImageFormat format)
    {
        using (bitmap)
        using (var image = SKImage.FromBitmap(bitmap))
        using (var data = image.Encode(format, 95))
        {
            return data.ToArray();
        }
    }

    /// <summary>
    /// inserts an EXIF block (APP1) with only the orientation tag (0x0112) after the JPEG start marker
    /// </summary>
    private static byte[] WithExifOrientation(byte[] jpeg, int orientation)
    {
        byte[] app1 =
        [
            0xFF, 0xE1, 0x00, 0x22, // APP1, length 34
            (byte)'E', (byte)'x', (byte)'i', (byte)'f', 0, 0,
            0x49, 0x49, 0x2A, 0x00, 0x08, 0x00, 0x00, 0x00, // TIFF little endian, first IFD at 8
            0x01, 0x00, // one entry
            0x12, 0x01, 0x03, 0x00, 0x01, 0x00, 0x00, 0x00, (byte)orientation, 0x00, 0x00, 0x00, // orientation, SHORT
            0x00, 0x00, 0x00, 0x00, // no next IFD
        ];
        return [.. jpeg.AsSpan(0, 2), .. app1, .. jpeg.AsSpan(2)];
    }

    /// <summary>
    /// a seekable stream that only claims its length; reading it would fail the test
    /// </summary>
    private sealed class HugeStream(long length) : Stream
    {
        public override bool CanRead => true;
        public override bool CanSeek => true;
        public override bool CanWrite => false;
        public override long Length => length;
        public override long Position { get; set; }
        public override void Flush() { }
        public override int Read(byte[] buffer, int offset, int count) => throw new InvalidOperationException("must not be read");
        public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();
        public override void SetLength(long value) => throw new NotSupportedException();
        public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();
    }
}
