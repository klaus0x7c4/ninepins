using NHibernate.Linq;
using NinePins.Contracts;
using NinePins.Desktop.I18n;
using NinePins.Desktop.Infrastructure;
using NinePins.Desktop.ViewModels;
using NinePins.Tests.Model;
using NinePins.Tests.Persistence;
using SkiaSharp;

namespace NinePins.Tests.Desktop;

public class PlayersViewModelTests : DatabaseTestBase
{
    private readonly FakeDialogs _dialogs = new();
    private readonly NoopLocalizer _localizer = new();
    private readonly FixedTimeProvider _time = new(new DateTimeOffset(2027, 3, 14, 10, 0, 0, TimeSpan.FromHours(1)));
    private readonly Club _club = new("KSV Musterstadt");

    [Fact]
    public void Load_Players_SortedByLastNameWithClubAndAgeGroup()
    {
        Save(_club, TestData.Season(2026),
            Player("Erika", "Beispiel", new(1985, 4, 2), Gender.Female),
            Player("Max", "Mustermann", new(2010, 5, 17), Gender.Male));

        var category = Open();

        Assert.Equal(["Beispiel, Erika", "Mustermann, Max"], category.Items.Select(item => item.Title));
        // the age groups seeded by the migration
        Assert.All(category.Items, item => Assert.StartsWith("KSV Musterstadt · ", item.Subtitle));
        Assert.Equal("PlayerForm.Search", category.SearchPlaceholder.Get(_localizer));
    }

    [Fact]
    public void Load_Player_FormShowsValuesAndAgeGroup()
    {
        var player = Player("Max", "Mustermann", new(2010, 5, 17), Gender.Male);
        player.PassNumber = "104711";
        Save(_club, new Club("SV Beispielhausen"), TestData.Season(2026), player);

        var form = Form(Open());

        Assert.Equal(("Max", "Mustermann", Gender.Male, new DateTime(2010, 5, 17), "104711"),
            (form.FirstName, form.LastName, form.Gender?.Value, form.BirthDate, form.PassNumber));
        Assert.Equal("KSV Musterstadt", form.Club?.Name);
        Assert.Equal(["KSV Musterstadt", "SV Beispielhausen"], form.Clubs.Select(club => club.Name));
        Assert.Equal("PlayerForm.AgeGroup", form.AgeGroupText?.Get(_localizer));
        Assert.Equal("PlayerForm.AgeGroup", form.SubHeading?.Get(_localizer));
        Assert.Equal("Max Mustermann", form.Heading.Get(_localizer));
        Assert.False(form.HasChanges);
    }

    [Fact]
    public async Task NewCommand_AfterPlayerOfClub_ClubPreselectedAndUnchanged()
    {
        var other = new Club("AAA Erster Verein");
        Save(other, _club, Player("Max", "Mustermann", new(1990, 5, 17), Gender.Male));
        var category = Open();

        await category.NewCommand.ExecuteAsync(null);

        var form = Form(category);
        Assert.Equal("KSV Musterstadt", form.Club?.Name);
        Assert.Null(form.Gender);
        Assert.Null(form.BirthDate);
        Assert.Null(form.AgeGroupText);
        Assert.Equal("MasterDataView.NewEntryHint", form.SubHeading?.Get(_localizer));
        Assert.False(form.HasChanges);
        Assert.True(await category.CanLeaveAsync());
        Assert.Equal(1, CountRows("Player"));
    }

    [Fact]
    public async Task CanLeaveAsync_NewPlayerWithPhoto_SavedWithJpeg()
    {
        Save(_club);
        var category = Open();
        await category.NewCommand.ExecuteAsync(null);
        var form = Form(category);
        form.FirstName = "Erika";
        form.LastName = "Beispiel";
        form.Gender = Choice<Gender>.For(Gender.Female);
        form.BirthDate = new DateTime(1985, 4, 2);
        form.PassNumber = " 104712 ";
        _dialogs.ImageFile = Picture(300, 400);
        await form.Photo.ChooseCommand.ExecuteAsync(null);

        Assert.True(await category.CanLeaveAsync());

        var player = Load("Beispiel");
        Assert.Equal(("Erika", Gender.Female, new DateOnly(1985, 4, 2), "104712", _club.Id),
            (player.FirstName, player.Gender, player.BirthDate, player.PassNumber, player.Club.Id));
        Assert.Equal(ImageFormat.Jpeg, player.Photo!.Format);
        Assert.Equal(["Beispiel, Erika"], category.Items.Select(item => item.Title));
    }

    [Fact]
    public async Task CanLeaveAsync_NewPlayerIncomplete_ErrorsAtFields()
    {
        Save(_club);
        var category = Open();
        await category.NewCommand.ExecuteAsync(null);
        Form(category).FirstName = "Erika";

        Assert.False(await category.CanLeaveAsync());

        var form = Form(category);
        Assert.Null(form.FirstNameError);
        Assert.Equal("ValidationError.LastNameRequired", form.LastNameError?.Get(_localizer));
        Assert.Equal("ValidationError.PlayerGenderRequired", form.GenderError?.Get(_localizer));
        Assert.Equal("ValidationError.PlayerBirthDateRequired", form.BirthDateError?.Get(_localizer));
        Assert.Equal(0, CountRows("Player"));
    }

    [Fact]
    public async Task CanLeaveAsync_PassNumberOfOtherPlayer_ErrorAtPassNumberAndNotSaved()
    {
        var first = Player("Erika", "Beispiel", new(1985, 4, 2), Gender.Female);
        first.PassNumber = "104711";
        Save(_club, first, Player("Max", "Mustermann", new(1990, 5, 17), Gender.Male));
        var category = Open();
        category.SelectedItem = category.Items.Single(item => item.Title == "Mustermann, Max");
        await Task.Yield();

        Form(category).PassNumber = "104711";

        Assert.False(await category.CanLeaveAsync());
        Assert.Equal("ValidationError.PassNumberInUse", Form(category).PassNumberError?.Get(_localizer));
        Assert.Null(Load("Mustermann").PassNumber);
    }

    [Fact]
    public async Task CanLeaveAsync_OwnPassNumberKept_Saved()
    {
        var player = Player("Max", "Mustermann", new(1990, 5, 17), Gender.Male);
        player.PassNumber = "104711";
        Save(_club, player);
        var category = Open();

        Form(category).FirstName = "Moritz";

        Assert.True(await category.CanLeaveAsync());
        Assert.Equal(("Moritz", "104711"), (Load("Mustermann").FirstName, Load("Mustermann").PassNumber));
    }

    [Fact]
    public async Task NewCommand_GenderAndBirthDateEntered_AgeGroupBehindNewHint()
    {
        Save(_club, TestData.Season(2026));
        var category = Open();
        await category.NewCommand.ExecuteAsync(null);

        Form(category).Gender = Choice<Gender>.For(Gender.Male);
        Form(category).BirthDate = new DateTime(1990, 5, 17);

        Assert.Equal("MasterDataView.NewEntryHint · PlayerForm.AgeGroup", Form(category).SubHeading?.Get(_localizer));
    }

    [Fact]
    public void AgeGroupText_BornAfterSeason_ReasonShown()
    {
        Save(_club, TestData.Season(2026), Player("Max", "Mustermann", new(1990, 5, 17), Gender.Male));
        var form = Form(Open());

        form.BirthDate = new DateTime(2028, 1, 1);

        Assert.Equal("ValidationError.BirthDateAfterAgeReferenceDate", form.AgeGroupText?.Get(_localizer));
    }

    [Fact]
    public async Task DeleteCommand_Confirmed_PlayerAndPhotoDeleted()
    {
        var player = Player("Max", "Mustermann", new(1990, 5, 17), Gender.Male);
        player.Photo = new Image([1, 2, 3], ImageFormat.Jpeg);
        Save(_club, player);
        _dialogs.Answer = messageBox => messageBox.Buttons.First(button => button.IsDestructive);
        var category = Open();

        await category.DeleteCommand.ExecuteAsync(null);

        Assert.Equal(0, CountRows("Player"));
        Assert.Equal(0, CountRows("Image"));
    }

    [Fact]
    public async Task DeleteCommand_PlayingRight_NotDeletedAndExplained()
    {
        var player = Player("Max", "Mustermann", new(1990, 5, 17), Gender.Male);
        var season = TestData.Season(2026);
        var association = TestData.Association();
        var league = TestData.League(season, association);
        var team = TestData.Team(_club);
        team.Register(league).GrantPlayingRight(player);
        Save(_club, player, season, association, league, team);
        var category = Open();

        await category.DeleteCommand.ExecuteAsync(null);

        var messageBox = Assert.Single(_dialogs.Shown);
        Assert.Equal(
            string.Join(Environment.NewLine, "PlayerForm.UsedByRegistrations.One", "PlayerForm.CannotDeleteHint", "MasterDataView.ArchiveInsteadHint"),
            messageBox.Message.Get(_localizer));
        Assert.Equal(1, CountRows("Player"));
    }

    [Fact]
    public async Task ArchiveCommand_Confirmed_ArchivedHiddenAndShownOnDemand()
    {
        Save(_club, Player("Erika", "Beispiel", new(1985, 4, 2), Gender.Female), Player("Max", "Mustermann", new(1990, 5, 17), Gender.Male));
        _dialogs.Answer = messageBox => messageBox.Buttons.First(button => button.IsDefault);
        var category = Open();
        Assert.True(category.CanArchive);
        Assert.Equal("Beispiel", Form(category).LastName);

        await category.ArchiveCommand.ExecuteAsync(null);

        Assert.Equal("MasterDataView.ArchiveQuestion", Assert.Single(_dialogs.Shown).Message.Get(_localizer));
        Assert.Equal(_time.GetUtcNow().UtcDateTime, Load("Beispiel").ArchivedAt);
        Assert.Equal(["Mustermann, Max"], category.Items.Select(item => item.Title));
        Assert.Equal("Mustermann", Form(category).LastName);

        category.ShowArchived = true;

        Assert.Equal([("Beispiel, Erika", true), ("Mustermann, Max", false)], category.Items.Select(item => (item.Title, item.IsArchived)));
    }

    [Fact]
    public async Task ArchiveCommand_Cancelled_NotArchived()
    {
        Save(_club, Player("Max", "Mustermann", new(1990, 5, 17), Gender.Male));
        _dialogs.Answer = messageBox => messageBox.Buttons.First(button => button.IsCancel);
        var category = Open();

        await category.ArchiveCommand.ExecuteAsync(null);

        Assert.Single(_dialogs.Shown);
        Assert.Null(Load("Mustermann").ArchivedAt);
        Assert.False(category.IsEditingArchived);
    }

    [Fact]
    public async Task ArchiveCommand_ArchivedShown_RestoredWithoutQuestion()
    {
        var player = Player("Max", "Mustermann", new(1990, 5, 17), Gender.Male);
        player.Archive(new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc));
        Save(_club, player);
        var category = Open();
        Assert.Empty(category.Items);
        category.ShowArchived = true;
        category.SelectedItem = category.Items[0];
        await Task.Yield();
        Assert.True(category.IsEditingArchived);

        await category.ArchiveCommand.ExecuteAsync(null);

        Assert.Empty(_dialogs.Shown);
        Assert.Null(Load("Mustermann").ArchivedAt);
        Assert.False(category.IsEditingArchived);
        Assert.False(Assert.Single(category.Items).IsArchived);
    }

    [Fact]
    public async Task ArchiveCommand_FormChanged_ChangesSavedFirst()
    {
        Save(_club, Player("Max", "Mustermann", new(1990, 5, 17), Gender.Male));
        _dialogs.Answer = messageBox => messageBox.Buttons.First(button => button.IsDefault);
        var category = Open();
        Form(category).FirstName = "Moritz";

        await category.ArchiveCommand.ExecuteAsync(null);

        var stored = Load("Mustermann");
        Assert.Equal("Moritz", stored.FirstName);
        Assert.NotNull(stored.ArchivedAt);
    }

    [Fact]
    public void ShowArchived_TurnedOffWhileArchivedShown_FirstActiveEntryOpened()
    {
        var archived = Player("Erika", "Beispiel", new(1985, 4, 2), Gender.Female);
        archived.Archive(new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc));
        Save(_club, archived, Player("Max", "Mustermann", new(1990, 5, 17), Gender.Male));
        var category = Open();
        category.ShowArchived = true;
        category.SelectedItem = category.Items.Single(item => item.IsArchived);

        category.ShowArchived = false;

        Assert.Equal("Mustermann", Form(category).LastName);
        Assert.False(category.IsEditingArchived);
    }

    [Fact]
    public void LoadForm_ArchivedClub_OfferedOnlyToItsPlayers()
    {
        var archivedClub = new Club("SV Ehemalig");
        archivedClub.Archive(new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc));
        var formerPlayer = new Player("Erika", "Beispiel", new(1985, 4, 2), Gender.Female, archivedClub);
        Save(_club, archivedClub, formerPlayer, Player("Max", "Mustermann", new(1990, 5, 17), Gender.Male));
        var category = Open();

        category.SelectedItem = category.Items.Single(item => item.Title == "Beispiel, Erika");
        Assert.Equal(["KSV Musterstadt", "SV Ehemalig"], Form(category).Clubs.Select(club => club.Name));
        category.SelectedItem = category.Items.Single(item => item.Title == "Mustermann, Max");

        Assert.Equal(["KSV Musterstadt"], Form(category).Clubs.Select(club => club.Name));
    }

    private PlayersViewModel Open()
    {
        var category = new PlayersViewModel(Database, _dialogs, new ImageImporter(), _time);
        category.Load();
        return category;
    }

    private static PlayerFormViewModel Form(PlayersViewModel category) => (PlayerFormViewModel)category.Form;

    private Player Player(string firstName, string lastName, DateOnly birthDate, Gender gender) =>
        new(firstName, lastName, birthDate, gender, _club);

    private Player Load(string lastName)
    {
        using var session = Database.OpenSession();
        var player = session.Query<Player>().Fetch(p => p.Club).Single(p => p.LastName == lastName);
        NHibernate.NHibernateUtil.Initialize(player.Photo);
        return player;
    }

    private static byte[] Picture(int width, int height)
    {
        using var bitmap = new SKBitmap(width, height);
        bitmap.Erase(SKColors.Teal);
        using var image = SKImage.FromBitmap(bitmap);
        using var data = image.Encode(SKEncodedImageFormat.Jpeg, 90);
        return data.ToArray();
    }
}
