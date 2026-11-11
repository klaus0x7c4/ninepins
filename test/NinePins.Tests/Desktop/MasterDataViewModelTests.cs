using NinePins.Contracts;
using NinePins.Desktop.I18n;
using NinePins.Desktop.Infrastructure;
using NinePins.Desktop.ViewModels;
using NinePins.Tests.Persistence;

namespace NinePins.Tests.Desktop;

public class MasterDataViewModelTests : DatabaseTestBase
{
    private readonly NavigationService _navigation = new();
    private readonly FakeDialogs _dialogs = new();

    [Fact]
    public void Constructor_New_FirstCategorySelected()
    {
        var page = TestPages.CreateMasterData(Database);

        Assert.Equal(MasterDataCategory.Players, page.SelectedCategory.Category);
    }

    [Fact]
    public void SelectedCategory_Changed_SubtitleShowsCategory()
    {
        var page = Open();
        var changed = new List<string?>();
        page.PropertyChanged += (_, e) => changed.Add(e.PropertyName);

        Select(page, MasterDataCategory.Clubs);

        Assert.Contains(nameof(MasterDataViewModel.Subtitle), changed);
        Assert.Equal("MasterDataCategory.Clubs", page.Subtitle.Get(new NoopLocalizer()));
    }

    [Fact]
    public void Categories_All_EveryCategoryOnce()
    {
        var page = TestPages.CreateMasterData(Database);

        Assert.Equal(Enum.GetValues<MasterDataCategory>().Order(), page.Categories.Select(c => c.Category).Order());
    }

    [Fact]
    public void Categories_All_FirstEntryOfEachGroupStartsGroup()
    {
        var page = TestPages.CreateMasterData(Database);

        var groupStarts = page.Categories.Where(c => c.StartsGroup).Select(c => c.Group);

        Assert.Equal(Enum.GetValues<MasterDataGroup>(), groupStarts);
    }

    [Fact]
    public void Open_FirstCategory_PlayersShown()
    {
        var page = Open();

        Assert.IsType<PlayersViewModel>(page.CurrentCategory);
    }

    [Theory]
    [InlineData(MasterDataCategory.Players, typeof(PlayersViewModel))]
    [InlineData(MasterDataCategory.Teams, typeof(TeamsViewModel))]
    [InlineData(MasterDataCategory.Clubs, typeof(ClubsViewModel))]
    [InlineData(MasterDataCategory.Leagues, typeof(LeaguesViewModel))]
    [InlineData(MasterDataCategory.Seasons, typeof(SeasonsViewModel))]
    [InlineData(MasterDataCategory.Associations, typeof(AssociationsViewModel))]
    [InlineData(MasterDataCategory.AgeGroups, typeof(AgeGroupsViewModel))]
    public async Task SelectedCategory_EveryCategory_ItsListShown(MasterDataCategory category, Type expected)
    {
        var page = Open();

        Select(page, category);
        await Task.Yield();

        Assert.IsType(expected, page.CurrentCategory);
    }

    [Fact]
    public void SelectedCategory_Associations_ListLoaded()
    {
        Save(new Association("Testkegelverband", "TKV"));
        var page = Open();

        Select(page, MasterDataCategory.Associations);

        var associations = Assert.IsType<AssociationsViewModel>(page.CurrentCategory);
        Assert.Equal(["Testkegelverband"], associations.Items.Select(item => item.Title));
    }

    [Fact]
    public async Task SelectedCategory_InvalidFormCorrect_StaysInCategory()
    {
        Save(new Association("Testkegelverband"));
        var page = Open();
        Select(page, MasterDataCategory.Associations);
        var associations = page.CurrentCategory!;
        ((AssociationFormViewModel)associations.Form).Name = " ";

        Select(page, MasterDataCategory.Clubs);
        await Task.Yield();

        Assert.Equal(MasterDataCategory.Associations, page.SelectedCategory.Category);
        Assert.Same(associations, page.CurrentCategory);
        Assert.Single(_dialogs.Shown);
    }

    [Fact]
    public async Task SelectedCategory_ChangedWhileMessageOpenThenCorrect_StaysInCategory()
    {
        Save(new Association("Testkegelverband"));
        var page = Open();
        Select(page, MasterDataCategory.Associations);
        var associations = page.CurrentCategory!;
        ((AssociationFormViewModel)associations.Form).Name = " ";
        var answer = new TaskCompletionSource<MessageBoxButton>();
        _dialogs.PendingAnswer = answer;

        Select(page, MasterDataCategory.Clubs);
        Select(page, MasterDataCategory.Seasons);
        answer.SetResult(_dialogs.Shown[0].Buttons.First(button => button.IsDefault));
        await Task.Yield();

        Assert.Equal(MasterDataCategory.Associations, page.SelectedCategory.Category);
        Assert.Same(associations, page.CurrentCategory);
        Assert.Single(_dialogs.Shown);
    }

    [Fact]
    public async Task SelectedCategory_ChangedWhileMessageOpenThenDiscard_FirstChoiceShown()
    {
        Save(new Association("Testkegelverband"));
        var page = Open();
        Select(page, MasterDataCategory.Associations);
        ((AssociationFormViewModel)page.CurrentCategory!.Form).Name = " ";
        var answer = new TaskCompletionSource<MessageBoxButton>();
        _dialogs.PendingAnswer = answer;

        Select(page, MasterDataCategory.Clubs);
        Select(page, MasterDataCategory.Seasons);
        answer.SetResult(_dialogs.Shown[0].Buttons.First(button => button.IsDestructive));
        await Task.Yield();

        Assert.Equal(MasterDataCategory.Clubs, page.SelectedCategory.Category);
        Assert.IsType<ClubsViewModel>(page.CurrentCategory);
        Assert.Single(_dialogs.Shown);
    }

    [Fact]
    public async Task OnNavigatingFromAsync_ChangedForm_Saved()
    {
        Save(new Association("Testkegelverband"));
        var page = Open();
        Select(page, MasterDataCategory.Associations);
        ((AssociationFormViewModel)page.CurrentCategory!.Form).Abbreviation = "TKV";

        Assert.True(await page.OnNavigatingFromAsync());

        using var session = Database.OpenSession();
        Assert.Equal("TKV", session.Query<Association>().Single().Abbreviation);
    }

    private MasterDataViewModel Open()
    {
        var page = TestPages.CreateMasterData(Database, _dialogs);
        _navigation.Start(page);
        return page;
    }

    private static void Select(MasterDataViewModel page, MasterDataCategory category)
    {
        page.SelectedCategory = page.Categories.Single(c => c.Category == category);
    }
}
