using Avalonia.Data.Converters;
using Avalonia.Media.Imaging;

namespace NinePins.Desktop.Views;

/// <summary>
/// converters for images stored in the database (club logos, player photos)
/// </summary>
public static class ImageConverters
{
    /// <summary>
    /// an encoded image (PNG or JPEG, as imported by <see cref="Infrastructure.ImageImporter"/>) to a bitmap
    /// for an <see cref="Avalonia.Controls.Image"/>; null stays null
    /// </summary>
    public static readonly IValueConverter FromBytes = new FuncValueConverter<byte[]?, Bitmap?>(content =>
    {
        if (content is null)
        {
            return null;
        }

        using var stream = new MemoryStream(content);
        return new Bitmap(stream);
    });
}
