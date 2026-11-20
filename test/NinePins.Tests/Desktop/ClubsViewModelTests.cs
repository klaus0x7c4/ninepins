using NHibernate.Linq;
using NinePins.Contracts;
using NinePins.Desktop.I18n;
using NinePins.Desktop.Infrastructure;
using NinePins.Desktop.ViewModels;
using NinePins.Tests.Model;
using NinePins.Tests.Persistence;
using SkiaSharp;

namespace NinePins.Tests.Desktop;

public class ClubsViewModelTests : DatabaseTestBase
{
    private readonly FakeDialogs _dialogs = new();
    private readonly MatchReportNotifier _notifier = new();
    private readonly NoopLocalizer _localizer = new();
    private readonly FixedTimeProvider _time = new(new DateTimeOffset(2027, 3, 14, 10, 0, 0, TimeSpan.FromHours(1)));

    [Fact]
    public void Load_AllClubsArchived_AllArchivedHintAndNoEntriesTextHidden()
    {
        var club = new Club("KSV Musterstadt");
        club.Archive(_time.GetUtcNow().UtcDateTime);
        Save(club);

        var category = Open();

        Assert.Empty(category.Items);
        Assert.Equal("MasterDataView.AllArchived", category.EmptyListHint?.Get(_localizer));
        Assert.False(category.IsEmpty);

        category.ShowArchived = true;

        Assert.Null(category.EmptyListHint);
    }

    [Fact]
    public void Load_Clubs_SortedByNameWithoutSubtitle()
    {
        Save(new Club("SV Beispielhausen"), new Club("KSV Musterstadt"));

        var category = Open();

        Assert.Equal(["KSV Musterstadt", "SV Beispielhausen"], category.Items.Select(item => item.Title));
        Assert.All(category.Items, item => Assert.Null(item.Subtitle));
        Assert.Equal("KSV Musterstadt", Form(category).Name);
        Assert.Equal("ClubForm.Search", category.SearchPlaceholder.Get(_localizer));
    }

    [Fact]
    public async Task CanLeaveAsync_ClubSaved_ClubChangedNotified()
    {
        var notified = 0;
        _notifier.ClubChanged += (_, _) => notified++;
        var category = Open();
        await category.NewCommand.ExecuteAsync(null);
        Form(category).Name = "KSV Musterstadt";

        Assert.True(await category.CanLeaveAsync());

        Assert.Equal(1, notified);
    }

    [Fact]
    public async Task CanLeaveAsync_NewClubWithLogo_StoredAsPng()
    {
        var category = Open();
        await category.NewCommand.ExecuteAsync(null);
        Form(category).Name = "KSV Musterstadt";
        _dialogs.ImageFile = Picture(2000, 1000, SKEncodedImageFormat.Jpeg);
        await Form(category).Logo.ChooseCommand.ExecuteAsync(null);

        Assert.True(await category.CanLeaveAsync());

        var club = Load("KSV Musterstadt");
        Assert.Equal(ImageFormat.Png, club.Logo!.Format);
        using var bitmap = SKBitmap.Decode(club.Logo.Content.ToArray());
        Assert.Equal((ImageImporter.MaxEdge, ImageImporter.MaxEdge / 2), (bitmap.Width, bitmap.Height));
    }

    [Fact]
    public async Task ChooseLogoCommand_Cancelled_Unchanged()
    {
        Save(new Club("KSV Musterstadt"));
        var category = Open();

        await Form(category).Logo.ChooseCommand.ExecuteAsync(null);

        Assert.Equal(1, _dialogs.ImageDialogsOpened);
        Assert.False(Form(category).Logo.HasImage);
        Assert.True(await category.CanLeaveAsync());
        Assert.Empty(_dialogs.Shown);
    }

    [Fact]
    public async Task ChooseLogoCommand_NoPicture_ErrorAtLogoAndUnchanged()
    {
        Save(new Club("KSV Musterstadt"));
        var category = Open();
        _dialogs.ImageFile = "kein Bild"u8.ToArray();

        await Form(category).Logo.ChooseCommand.ExecuteAsync(null);

        Assert.Equal("ValidationError.ImageUnreadable", Form(category).Logo.Error?.Get(_localizer));
        Assert.False(Form(category).Logo.HasImage);
        Assert.False(Form(category).HasChanges);
    }

    [Fact]
    public async Task CanLeaveAsync_LogoReplaced_OldImageDeleted()
    {
        Save(new Club("KSV Musterstadt") { Logo = new Image([1, 2, 3], ImageFormat.Png) });
        var category = Open();
        Assert.True(Form(category).Logo.HasImage);
        _dialogs.ImageFile = Picture(20, 10, SKEncodedImageFormat.Png);
        await Form(category).Logo.ChooseCommand.ExecuteAsync(null);

        Assert.True(await category.CanLeaveAsync());

        Assert.Equal(1, CountRows("Image"));
        Assert.NotEqual([1, 2, 3], Load("KSV Musterstadt").Logo!.Content.ToArray());
    }

    [Fact]
    public async Task CanLeaveAsync_LogoRemoved_ImageDeleted()
    {
        Save(new Club("KSV Musterstadt") { Logo = new Image([1, 2, 3], ImageFormat.Png) });
        var category = Open();

        Form(category).Logo.RemoveCommand.Execute(null);

        Assert.True(Form(category).HasChanges);
        Assert.True(await category.CanLeaveAsync());
        Assert.Null(Load("KSV Musterstadt").Logo);
        Assert.Equal(0, CountRows("Image"));
    }

    [Fact]
    public async Task CanLeaveAsync_NameOnlyChanged_LogoKept()
    {
        Save(new Club("KSV Musterstadt") { Logo = new Image([1, 2, 3], ImageFormat.Png) });
        var category = Open();

        Form(category).Name = "KSV Musterstadt 1920";

        Assert.True(await category.CanLeaveAsync());
        Assert.Equal([1, 2, 3], Load("KSV Musterstadt 1920").Logo!.Content.ToArray());
        Assert.Equal(1, CountRows("Image"));
    }

    [Fact]
    public async Task CanLeaveAsync_NameEmpty_ErrorAtName()
    {
        Save(new Club("KSV Musterstadt"));
        var category = Open();
        Form(category).Name = " ";

        Assert.False(await category.CanLeaveAsync());

        Assert.Equal("ValidationError.NameRequired", Form(category).NameError?.Get(_localizer));
    }

    [Fact]
    public async Task DeleteCommand_Confirmed_ClubAndLogoDeleted()
    {
        Save(new Club("KSV Musterstadt") { Logo = new Image([1, 2, 3], ImageFormat.Png) });
        _dialogs.Answer = messageBox => messageBox.Buttons.First(button => button.IsDestructive);
        var category = Open();

        await category.DeleteCommand.ExecuteAsync(null);

        Assert.Equal(0, CountRows("Club"));
        Assert.Equal(0, CountRows("Image"));
    }

    [Fact]
    public async Task DeleteCommand_TeamsAndPlayersBelongToIt_NotDeletedAndExplained()
    {
        var club = new Club("KSV Musterstadt");
        Save(club, TestData.Team(club), TestData.Player(club), TestData.Player(club));
        var category = Open();

        await category.DeleteCommand.ExecuteAsync(null);

        var messageBox = Assert.Single(_dialogs.Shown);
        Assert.Equal(
            string.Join(Environment.NewLine, "ClubForm.UsedByTeams.One", "ClubForm.UsedByPlayers.Other", "ClubForm.CannotDeleteHint",
                "MasterDataView.ArchiveInsteadHint"),
            messageBox.Message.Get(_localizer));
        Assert.Equal(1, CountRows("Club"));
    }

    private ClubsViewModel Open()
    {
        var category = new ClubsViewModel(Database, _dialogs, new ImageImporter(), _notifier, _time);
        category.Load();
        return category;
    }

    private static ClubFormViewModel Form(ClubsViewModel category) => (ClubFormViewModel)category.Form;

    private Club Load(string name)
    {
        using var session = Database.OpenSession();
        var club = session.Query<Club>().Single(c => c.Name == name);
        NHibernate.NHibernateUtil.Initialize(club.Logo);
        return club;
    }

    private static byte[] Picture(int width, int height, SKEncodedImageFormat format)
    {
        using var bitmap = new SKBitmap(width, height);
        bitmap.Erase(SKColors.Teal);
        using var image = SKImage.FromBitmap(bitmap);
        using var data = image.Encode(format, 90);
        return data.ToArray();
    }
}
