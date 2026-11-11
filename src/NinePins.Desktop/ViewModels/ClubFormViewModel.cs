using CommunityToolkit.Mvvm.ComponentModel;
using NinePins.Contracts;
using NinePins.Desktop.I18n;
using NinePins.Desktop.Infrastructure;

namespace NinePins.Desktop.ViewModels;

/// <summary>
/// form of a club: name and optional logo (Q45); the association belongs to the league, not to the club
/// (Q82). The logo is imported as PNG (ADR-0017) and replaced in the database when the form is saved.
/// </summary>
public sealed partial class ClubFormViewModel : ViewModelBase, IMasterDataForm
{
    private static readonly ILocalizable NewTitle = new Localized("ClubForm.New");
    private static readonly ILocalizable NewSubtitle = new Localized("MasterDataView.NewEntryHint");

    private FormValues? _loaded;

    public ClubFormViewModel(IDialogService dialogs, ImageImporter importer)
    {
        ArgumentNullException.ThrowIfNull(dialogs);
        ArgumentNullException.ThrowIfNull(importer);

        Logo = new ImageFieldViewModel(dialogs, importer, ImageFormat.Png, "ClubForm.Logo");
    }

    public static int MaxNameLength => Club.MaxNameLength;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Heading))]
    public partial string? Name { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Heading), nameof(SubHeading))]
    public partial bool IsNew { get; private set; }

    [ObservableProperty]
    public partial ILocalizable? NameError { get; private set; }

    /// <summary>
    /// the optional logo, imported as PNG
    /// </summary>
    public ImageFieldViewModel Logo { get; }

    /// <summary>
    /// header of the form: the name, "New club" while none is entered
    /// </summary>
    public ILocalizable Heading => string.IsNullOrWhiteSpace(Name) ? NewTitle : new NotLocalized(Name.Trim());

    /// <summary>
    /// below the header: the hint that a new entry is saved when it is left
    /// </summary>
    public ILocalizable? SubHeading => IsNew ? NewSubtitle : null;

    public bool HasChanges => CurrentValues() != _loaded || Logo.HasChanges;

    /// <summary>
    /// shows <paramref name="club"/>; null: a new club, which counts as unchanged until something is entered
    /// </summary>
    public void Load(Club? club)
    {
        Name = club?.Name;
        IsNew = club is null;
        NameError = null;
        Logo.Load(club?.Logo);
        _loaded = CurrentValues();
    }

    /// <summary>
    /// checks the input with the rules of <see cref="Club"/> and shows the errors at the fields
    /// </summary>
    /// <returns>the errors in the order of the fields; empty if the input is valid</returns>
    public IReadOnlyList<ILocalizable> Validate()
    {
        // a club only for checking the input; its constructor value is a valid placeholder
        var probe = new Club("-");
        NameError = ValidationTexts.Check(() => probe.Name = Name!);
        return NameError is null ? [] : [NameError];
    }

    /// <summary>
    /// a new club with the input; <see cref="Validate"/> must have succeeded
    /// </summary>
    public Club CreateClub()
    {
        var club = new Club(Name!);
        ApplyTo(club);
        return club;
    }

    /// <summary>
    /// copies the input into <paramref name="club"/>; a changed logo becomes a new image, the replaced one is
    /// deleted by the database (trigger of the migration DeleteReplacedImages)
    /// </summary>
    public void ApplyTo(Club club)
    {
        ArgumentNullException.ThrowIfNull(club);

        club.Name = Name!;
        club.Logo = Logo.ToImage(club.Logo);
    }

    /// <summary>
    /// marks the current input as saved
    /// </summary>
    public void AcceptChanges()
    {
        IsNew = false;
        Logo.AcceptChanges();
        _loaded = CurrentValues();
    }

    partial void OnNameChanged(string? value) => NameError = null;

    /// <summary>
    /// the name is compared trimmed, as the entity stores it
    /// </summary>
    private FormValues CurrentValues() => new(string.IsNullOrWhiteSpace(Name) ? null : Name.Trim());

    private sealed record FormValues(string? Name);
}
