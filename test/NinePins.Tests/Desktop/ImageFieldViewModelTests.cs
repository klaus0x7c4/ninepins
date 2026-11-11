using NinePins.Contracts;
using NinePins.Desktop.I18n;
using NinePins.Desktop.Infrastructure;
using NinePins.Desktop.ViewModels;
using SkiaSharp;

namespace NinePins.Tests.Desktop;

public class ImageFieldViewModelTests
{
    private readonly FakeDialogs _dialogs = new();

    [Fact]
    public async Task ChooseCommand_PictureChosen_ShownAsChange()
    {
        var field = CreateField();
        field.Load(null);
        _dialogs.ImageFile = Picture();

        await field.ChooseCommand.ExecuteAsync(null);

        Assert.True(field.HasImage);
        Assert.True(field.HasChanges);
    }

    [Fact]
    public async Task ChooseCommand_OtherEntryLoadedWhileChoosing_ImportDiscarded()
    {
        var field = CreateField();
        field.Load(null);
        _dialogs.PendingImageDialog = new TaskCompletionSource<Stream?>();
        var choosing = field.ChooseCommand.ExecuteAsync(null);

        var otherImage = new Image([1, 2, 3], ImageFormat.Jpeg);
        field.Load(otherImage);
        _dialogs.PendingImageDialog.SetResult(new MemoryStream(Picture()));
        await choosing;

        Assert.Equal([1, 2, 3], field.Content);
        Assert.False(field.HasChanges);
        Assert.Same(otherImage, field.ToImage(otherImage));
    }

    [Fact]
    public async Task ChooseCommand_OtherEntryLoadedWhileChoosingInvalidFile_NoError()
    {
        var field = CreateField();
        field.Load(null);
        _dialogs.PendingImageDialog = new TaskCompletionSource<Stream?>();
        var choosing = field.ChooseCommand.ExecuteAsync(null);

        field.Load(null);
        _dialogs.PendingImageDialog.SetResult(new MemoryStream("kein Bild"u8.ToArray()));
        await choosing;

        Assert.Null(field.Error);
    }

    [Fact]
    public async Task ChooseCommand_NoReadAccessWhenOpening_UnreadableErrorAndUnchanged()
    {
        var field = CreateField();
        field.Load(null);
        _dialogs.PendingImageDialog = new TaskCompletionSource<Stream?>();
        _dialogs.PendingImageDialog.SetException(new UnauthorizedAccessException());

        await field.ChooseCommand.ExecuteAsync(null);

        Assert.Equal("ValidationError.ImageUnreadable", field.Error?.Get(new NoopLocalizer()));
        Assert.False(field.HasChanges);
    }

    [Fact]
    public async Task ChooseCommand_NoReadAccessWhenReading_UnreadableErrorAndUnchanged()
    {
        var field = CreateField();
        field.Load(null);
        _dialogs.PendingImageDialog = new TaskCompletionSource<Stream?>();
        _dialogs.PendingImageDialog.SetResult(new UnreadableStream());

        await field.ChooseCommand.ExecuteAsync(null);

        Assert.Equal("ValidationError.ImageUnreadable", field.Error?.Get(new NoopLocalizer()));
        Assert.False(field.HasChanges);
    }

    private ImageFieldViewModel CreateField() =>
        new(_dialogs, new ImageImporter(), ImageFormat.Jpeg, "PlayerForm.Photo");

    private static byte[] Picture()
    {
        using var bitmap = new SKBitmap(30, 40);
        bitmap.Erase(SKColors.Teal);
        using var image = SKImage.FromBitmap(bitmap);
        using var data = image.Encode(SKEncodedImageFormat.Jpeg, 90);
        return data.ToArray();
    }

    /// <summary>
    /// a file the user may open but not read, e.g. restricted by the operating system
    /// </summary>
    private sealed class UnreadableStream : MemoryStream
    {
        public override int Read(byte[] buffer, int offset, int count) => throw new UnauthorizedAccessException();

        public override int Read(Span<byte> buffer) => throw new UnauthorizedAccessException();
    }
}
