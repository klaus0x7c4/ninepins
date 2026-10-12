using NinePins.Contracts.Validation;

namespace NinePins.Contracts;

/// <summary>
/// an image stored in the database, e.g. a club logo or a player photo (Q46); immutable, a changed
/// image is replaced by a new instance
/// </summary>
/// <remarks>
/// an entity of its own (instead of a property of the owner), so lists of players or clubs can be
/// loaded without the image content. Large images are downscaled when they are imported (M4).
/// </remarks>
public class Image : Entity
{
    private byte[] _content = [];

    /// <param name="content">encoded image; copied</param>
    /// <param name="format">encoding of <paramref name="content"/></param>
    /// <exception cref="DomainValidationException"><see cref="ValidationError.ImageEmpty"/></exception>
    public Image(byte[] content, ImageFormat format)
    {
        ArgumentNullException.ThrowIfNull(content);
        if (content.Length == 0)
        {
            throw new DomainValidationException(ValidationError.ImageEmpty);
        }

        _content = [.. content];
        Format = Guard.Defined(format);
    }

    protected Image()
    {
    }

    public virtual ReadOnlyMemory<byte> Content => _content;

    public virtual ImageFormat Format { get; protected set; }
}
