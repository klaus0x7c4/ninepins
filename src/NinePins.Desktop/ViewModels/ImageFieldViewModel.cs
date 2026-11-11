using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using NinePins.Contracts;
using NinePins.Contracts.Validation;
using NinePins.Desktop.I18n;
using NinePins.Desktop.Infrastructure;

namespace NinePins.Desktop.ViewModels;

/// <summary>
/// optional image of a form, e.g. the logo of a club or the photo of a player: preview, choose a file
/// (imported by <see cref="ImageImporter"/>, ADR-0017) and remove; the texts name the kind of image
/// </summary>
public sealed partial class ImageFieldViewModel : ViewModelBase
{
    private readonly IDialogService _dialogs;
    private readonly ImageImporter _importer;
    private readonly ImageFormat _format;
    private byte[]? _loaded;

    // counts the calls of Load: an import still running when another entry is loaded is discarded
    private int _loadCount;

    /// <param name="format">format of the imported image, e.g. PNG for a logo, JPEG for a photo</param>
    /// <param name="textKeyPrefix">prefix of the texts, e.g. "ClubForm.Logo": the keys
    /// "&lt;prefix&gt;" (section title), ".Hint" (with the maximum edge), ".None", ".Choose", ".ChooseTitle"
    /// and ".Remove"</param>
    public ImageFieldViewModel(IDialogService dialogs, ImageImporter importer, ImageFormat format, string textKeyPrefix)
    {
        ArgumentNullException.ThrowIfNull(dialogs);
        ArgumentNullException.ThrowIfNull(importer);
        ArgumentException.ThrowIfNullOrEmpty(textKeyPrefix);

        _dialogs = dialogs;
        _importer = importer;
        _format = format;
        Title = new Localized(textKeyPrefix);
        Hint = new Localized($"{textKeyPrefix}.Hint", ImageImporter.MaxEdge);
        NoneText = new Localized($"{textKeyPrefix}.None");
        ChooseText = new Localized($"{textKeyPrefix}.Choose");
        ChooseTitle = new Localized($"{textKeyPrefix}.ChooseTitle");
        RemoveText = new Localized($"{textKeyPrefix}.Remove");
    }

    public ILocalizable Title { get; }

    public ILocalizable Hint { get; }

    /// <summary>
    /// shown in the preview without an image
    /// </summary>
    public ILocalizable NoneText { get; }

    public ILocalizable ChooseText { get; }

    /// <summary>
    /// title of the open dialog
    /// </summary>
    public ILocalizable ChooseTitle { get; }

    public ILocalizable RemoveText { get; }

    /// <summary>
    /// the encoded image for the preview; null without image
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasImage))]
    [NotifyCanExecuteChangedFor(nameof(RemoveCommand))]
    public partial byte[]? Content { get; private set; }

    /// <summary>
    /// the chosen file could not be imported
    /// </summary>
    [ObservableProperty]
    public partial ILocalizable? Error { get; private set; }

    public bool HasImage => Content is not null;

    /// <summary>
    /// another image was chosen or the image was removed since <see cref="Load"/> or <see cref="AcceptChanges"/>;
    /// compared by reference, a chosen image is a new array
    /// </summary>
    public bool HasChanges => !ReferenceEquals(Content, _loaded);

    /// <summary>
    /// shows <paramref name="image"/>; null: no image
    /// </summary>
    public void Load(Image? image)
    {
        _loadCount++;
        Content = image?.Content.ToArray();
        Error = null;
        _loaded = Content;
    }

    /// <summary>
    /// the image to store if it was changed: a new image (the replaced one is deleted by the database,
    /// migration DeleteReplacedImages) or null if removed
    /// </summary>
    /// <param name="current">the stored image, kept if unchanged</param>
    public Image? ToImage(Image? current)
    {
        if (!HasChanges)
        {
            return current;
        }

        return Content is null ? null : new Image(Content, _format);
    }

    /// <summary>
    /// marks the current image as saved
    /// </summary>
    public void AcceptChanges() => _loaded = Content;

    [RelayCommand]
    private async Task ChooseAsync()
    {
        // the form may show another entry when the dialog or the import has finished
        var loadCount = _loadCount;
        Stream? file;
        try
        {
            file = await _dialogs.OpenImageAsync(ChooseTitle);
        }
        catch (Exception exception) when (IsUnreadable(exception))
        {
            ShowImported(loadCount, Content, ValidationError.ImageUnreadable.ToLocalizable());
            return;
        }
        if (file is null)
        {
            return;
        }

        if (loadCount != _loadCount)
        {
            await file.DisposeAsync();
            return;
        }

        try
        {
            // decoding a large picture takes a moment; the window stays responsive
            var image = await Task.Run(() =>
            {
                using (file)
                {
                    return _importer.Import(file, _format);
                }
            });
            ShowImported(loadCount, image.Content.ToArray(), null);
        }
        catch (DomainValidationException exception)
        {
            ShowImported(loadCount, Content, exception.ToLocalizable());
        }
        catch (Exception exception) when (IsUnreadable(exception))
        {
            ShowImported(loadCount, Content, ValidationError.ImageUnreadable.ToLocalizable());
        }
    }

    /// <summary>
    /// the chosen file cannot be read, e.g. it is locked or the user has no read access; shown at the field
    /// </summary>
    private static bool IsUnreadable(Exception exception) => exception is IOException or UnauthorizedAccessException;

    /// <summary>
    /// shows the result of an import unless another entry was loaded meanwhile
    /// </summary>
    private void ShowImported(int loadCount, byte[]? content, ILocalizable? error)
    {
        if (loadCount != _loadCount)
        {
            return;
        }

        Content = content;
        Error = error;
    }

    [RelayCommand(CanExecute = nameof(HasImage))]
    private void Remove()
    {
        Content = null;
        Error = null;
    }
}
