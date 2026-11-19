using CommunityToolkit.Mvvm.ComponentModel;
using NinePins.Contracts;
using NinePins.Contracts.Validation;
using NinePins.Desktop.I18n;
using NinePins.Desktop.Infrastructure;

namespace NinePins.Desktop.ViewModels;

/// <summary>
/// form of a player: name, gender, birth date, optional pass number (unique, Q50), home club and an
/// optional photo (Q45); shows the age group of the current season calculated from gender and birth date
/// (Q29). The input is checked by the rules of <see cref="Player"/> itself (ADR-0011).
/// </summary>
public sealed partial class PlayerFormViewModel : ViewModelBase, IMasterDataForm
{
    private static readonly ILocalizable NewTitle = new Localized("PlayerForm.New");
    private const string SubHeadingSeparator = " · ";

    private static readonly ILocalizable NewSubtitle = new Localized("MasterDataView.NewEntryHint");

    private IReadOnlyList<AgeGroup> _ageGroups = [];
    private Season? _season;
    private FormValues? _loaded;

    public PlayerFormViewModel(IDialogService dialogs, ImageImporter importer)
    {
        ArgumentNullException.ThrowIfNull(dialogs);
        ArgumentNullException.ThrowIfNull(importer);

        Photo = new ImageFieldViewModel(dialogs, importer, ImageFormat.Jpeg, "PlayerForm.Photo");
    }

    public static int MaxNameLength => Player.MaxNameLength;

    public static int MaxPassNumberLength => Player.MaxPassNumberLength;

    public static IReadOnlyList<Choice<Gender>> Genders => Choice<Gender>.Values;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Heading))]
    public partial string? FirstName { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Heading))]
    public partial string? LastName { get; set; }

    /// <summary>
    /// null until chosen for a new player
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(AgeGroupText), nameof(SubHeading))]
    public partial Choice<Gender>? Gender { get; set; }

    /// <summary>
    /// DateTime, because the date picker works with DateTime; only the date is used
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(AgeGroupText), nameof(SubHeading))]
    public partial DateTime? BirthDate { get; set; }

    [ObservableProperty]
    public partial string? PassNumber { get; set; }

    /// <summary>
    /// the clubs to choose from, sorted by name
    /// </summary>
    [ObservableProperty]
    public partial IReadOnlyList<EntityChoice> Clubs { get; private set; } = [];

    /// <summary>
    /// null only if there is no club yet
    /// </summary>
    [ObservableProperty]
    public partial EntityChoice? Club { get; set; }

    /// <summary>
    /// the optional passport-style photo, imported as JPEG
    /// </summary>
    public ImageFieldViewModel Photo { get; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Heading), nameof(SubHeading))]
    public partial bool IsNew { get; private set; }

    [ObservableProperty]
    public partial ILocalizable? FirstNameError { get; private set; }

    [ObservableProperty]
    public partial ILocalizable? LastNameError { get; private set; }

    [ObservableProperty]
    public partial ILocalizable? GenderError { get; private set; }

    [ObservableProperty]
    public partial ILocalizable? BirthDateError { get; private set; }

    [ObservableProperty]
    public partial ILocalizable? PassNumberError { get; private set; }

    [ObservableProperty]
    public partial ILocalizable? ClubError { get; private set; }

    /// <summary>
    /// header of the form: "First name Last name", "New player" while no name is entered
    /// </summary>
    public ILocalizable Heading =>
        string.Join(' ', new[] { FirstName, LastName }.Where(name => !string.IsNullOrWhiteSpace(name)).Select(name => name!.Trim())) is { Length: > 0 } fullName
            ? new NotLocalized(fullName)
            : NewTitle;

    /// <summary>
    /// below the header: the hint that a new entry is saved when it is left and the age group of the
    /// current season, e.g. "Age group in the season 2026/2027: men"; null if neither is shown
    /// </summary>
    public ILocalizable? SubHeading
    {
        get
        {
            var parts = new[] { IsNew ? NewSubtitle : null, AgeGroupText }.OfType<ILocalizable>().ToList();
            return parts.Count == 0 ? null : new LocalizedJoin(SubHeadingSeparator, parts);
        }
    }

    /// <summary>
    /// the age group in the current season, e.g. "Age group in 2026/2027: U18 male"; null while gender or
    /// birth date is missing or if there is no current season
    /// </summary>
    public ILocalizable? AgeGroupText
    {
        get
        {
            if (_season is null || Gender?.Value is not { } gender || BirthDate is not { } birthDate)
            {
                return null;
            }

            try
            {
                var ageGroup = AgeGroupCalculator.FindAgeGroup(_ageGroups, gender, DateOnly.FromDateTime(birthDate), _season);
                return ageGroup is null
                    ? new Localized("PlayerForm.NoAgeGroup", _season.Name)
                    : new Localized("PlayerForm.AgeGroup", _season.Name, ageGroup.Name);
            }
            catch (DomainValidationException exception)
            {
                return exception.ToLocalizable();
            }
        }
    }

    public bool HasChanges => CurrentValues() != _loaded || Photo.HasChanges;

    /// <summary>
    /// the age groups and the season for <see cref="AgeGroupText"/>
    /// </summary>
    /// <param name="season">the current season; null if there is none</param>
    public void SetAgeGroups(IReadOnlyList<AgeGroup> ageGroups, Season? season)
    {
        ArgumentNullException.ThrowIfNull(ageGroups);

        _ageGroups = ageGroups;
        _season = season;
        OnPropertyChanged(nameof(AgeGroupText));
        OnPropertyChanged(nameof(SubHeading));
    }

    /// <summary>
    /// shows <paramref name="player"/>
    /// </summary>
    /// <param name="clubs">the clubs to choose from</param>
    public void Load(Player player, IReadOnlyList<EntityChoice> clubs)
    {
        ArgumentNullException.ThrowIfNull(player);

        Show(player.FirstName, player.LastName, Choice<Gender>.For(player.Gender), player.BirthDate, player.PassNumber, clubs, player.Club.Id);
        Photo.Load(player.Photo);
        IsNew = false;
        _loaded = CurrentValues();
    }

    /// <summary>
    /// shows a new player of <paramref name="clubId"/>; it counts as unchanged until something is entered
    /// (an untouched new entry is not saved)
    /// </summary>
    /// <param name="clubs">the clubs to choose from</param>
    /// <param name="clubId">the preselected club, e.g. the one of the player shown before</param>
    public void LoadNew(IReadOnlyList<EntityChoice> clubs, Guid? clubId)
    {
        Show(null, null, null, null, null, clubs, clubId);
        Photo.Load(null);
        IsNew = true;
        _loaded = CurrentValues();
    }

    /// <summary>
    /// checks the input with the rules of <see cref="Player"/> and shows the errors at the fields; the
    /// uniqueness of the pass number is checked when saving (<see cref="ShowPassNumberInUse"/>)
    /// </summary>
    /// <returns>the errors in the order of the fields; empty if the input is valid</returns>
    public IReadOnlyList<ILocalizable> Validate()
    {
        // a player only for checking the input; its constructor values are valid placeholders
        var probe = new Player("-", "-", Player.MinBirthDate, Contracts.Gender.Female, new Club("-"));
        FirstNameError = ValidationTexts.Check(() => probe.FirstName = FirstName!);
        LastNameError = ValidationTexts.Check(() => probe.LastName = LastName!);
        GenderError = Gender is null ? ValidationError.PlayerGenderRequired.ToLocalizable() : null;
        BirthDateError = BirthDate is { } birthDate
            ? ValidationTexts.Check(() => probe.BirthDate = DateOnly.FromDateTime(birthDate))
            : ValidationError.PlayerBirthDateRequired.ToLocalizable();
        PassNumberError = ValidationTexts.Check(() => probe.PassNumber = PassNumber);
        ClubError = Club is null ? ValidationError.PlayerClubRequired.ToLocalizable() : null;

        return new[] { FirstNameError, LastNameError, GenderError, BirthDateError, PassNumberError, ClubError }
            .OfType<ILocalizable>()
            .ToList();
    }

    /// <summary>
    /// shows at the pass number that another player has it
    /// </summary>
    public void ShowPassNumberInUse() => PassNumberError = ValidationError.PassNumberInUse.ToLocalizable();

    /// <summary>
    /// a new player of <paramref name="club"/> with the input; <see cref="Validate"/> must have succeeded
    /// </summary>
    /// <param name="club">the chosen <see cref="Club"/></param>
    public Player CreatePlayer(Club club)
    {
        return new Player(FirstName!, LastName!, DateOnly.FromDateTime(BirthDate!.Value), Gender!.RequiredValue, club)
        {
            PassNumber = PassNumber,
            Photo = Photo.ToImage(null),
        };
    }

    /// <summary>
    /// copies the input into <paramref name="player"/>; <see cref="Validate"/> must have succeeded
    /// </summary>
    /// <param name="club">the chosen <see cref="Club"/></param>
    public void ApplyTo(Player player, Club club)
    {
        ArgumentNullException.ThrowIfNull(player);

        player.FirstName = FirstName!;
        player.LastName = LastName!;
        player.Gender = Gender!.RequiredValue;
        player.BirthDate = DateOnly.FromDateTime(BirthDate!.Value);
        player.PassNumber = PassNumber;
        player.Club = club;
        player.Photo = Photo.ToImage(player.Photo);
    }

    /// <summary>
    /// marks the current input as saved
    /// </summary>
    public void AcceptChanges()
    {
        IsNew = false;
        Photo.AcceptChanges();
        _loaded = CurrentValues();
    }

    partial void OnFirstNameChanged(string? value) => FirstNameError = null;

    partial void OnLastNameChanged(string? value) => LastNameError = null;

    partial void OnGenderChanged(Choice<Gender>? value) => GenderError = null;

    partial void OnBirthDateChanged(DateTime? value) => BirthDateError = null;

    partial void OnPassNumberChanged(string? value) => PassNumberError = null;

    partial void OnClubChanged(EntityChoice? value) => ClubError = null;

    private void Show(string? firstName, string? lastName, Choice<Gender>? gender, DateOnly? birthDate, string? passNumber,
        IReadOnlyList<EntityChoice> clubs, Guid? clubId)
    {
        ArgumentNullException.ThrowIfNull(clubs);

        FirstName = firstName;
        LastName = lastName;
        Gender = gender;
        BirthDate = birthDate?.ToDateTime(TimeOnly.MinValue);
        PassNumber = passNumber;
        Clubs = clubs;
        Club = clubs.FirstOrDefault(club => club.Id == clubId) ?? clubs.FirstOrDefault();
        FirstNameError = null;
        LastNameError = null;
        GenderError = null;
        BirthDateError = null;
        PassNumberError = null;
        ClubError = null;
    }

    /// <summary>
    /// texts are compared trimmed and with empty as null, as the entity stores them; the date without time
    /// </summary>
    private FormValues CurrentValues() => new(
        Normalize(FirstName),
        Normalize(LastName),
        Gender?.Value,
        BirthDate?.Date,
        Normalize(PassNumber),
        Club?.Id);

    private static string? Normalize(string? text) => string.IsNullOrWhiteSpace(text) ? null : text.Trim();

    private sealed record FormValues(
        string? FirstName,
        string? LastName,
        Gender? Gender,
        DateTime? BirthDate,
        string? PassNumber,
        Guid? ClubId);
}
