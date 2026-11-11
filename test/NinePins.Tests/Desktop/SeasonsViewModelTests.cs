using NHibernate.Linq;
using NinePins.Contracts;
using NinePins.Desktop.I18n;
using NinePins.Desktop.ViewModels;
using NinePins.Tests.Model;
using NinePins.Tests.Persistence;

namespace NinePins.Tests.Desktop;

public class SeasonsViewModelTests : DatabaseTestBase
{
    private readonly FakeDialogs _dialogs = new();
    private readonly NoopLocalizer _localizer = new();
    private readonly FixedTimeProvider _time = new(new DateTimeOffset(2027, 3, 14, 10, 0, 0, TimeSpan.FromHours(1)));

    [Fact]
    public void Load_Seasons_NewestFirstWithPeriod()
    {
        Save(TestData.Season(2025), TestData.Season(2026), new Season("Übergangssaison", new(2024, 1, 1), new(2024, 6, 30)));

        var category = Open();

        Assert.Equal(["2026/2027", "2025/2026", "Übergangssaison"], category.Items.Select(item => item.Title));
        Assert.Equal(
            string.Format(System.Globalization.CultureInfo.CurrentCulture, "{0:d} – {1:d}", new DateOnly(2026, 7, 1), new DateOnly(2027, 6, 30)),
            category.Items[0].Subtitle);
        Assert.Equal("2026/2027", Form(category).Name);
        Assert.Equal("SeasonForm.Search", category.SearchPlaceholder.Get(_localizer));
    }

    [Fact]
    public async Task NewCommand_SeasonsExist_NextSportsYearSavedWhenLeft()
    {
        Save(TestData.Season(2025), TestData.Season(2026));
        var category = Open();

        await category.NewCommand.ExecuteAsync(null);

        Assert.Equal("2027/2028", Form(category).Name);
        Assert.Equal(new DateTime(2027, 7, 1), Form(category).StartDate);
        Assert.Equal(new DateTime(2028, 6, 30), Form(category).EndDate);
        Assert.True(Form(category).HasChanges);
        Assert.True(await category.CanLeaveAsync());
        var season = Load("2027/2028");
        Assert.Equal((new DateOnly(2027, 7, 1), new DateOnly(2028, 6, 30)), (season.StartDate, season.EndDate));
    }

    [Fact]
    public async Task NewCommand_NoSeason_CurrentSportsYearSuggested()
    {
        var category = Open();

        await category.NewCommand.ExecuteAsync(null);

        Assert.Equal("2026/2027", Form(category).Name);
        Assert.Equal(new DateTime(2026, 7, 1), Form(category).StartDate);
    }

    [Fact]
    public async Task DeleteCommand_NewSuggestion_DiscardedWithoutSaving()
    {
        Save(TestData.Season(2026));
        var category = Open();
        await category.NewCommand.ExecuteAsync(null);

        await category.DeleteCommand.ExecuteAsync(null);

        Assert.Equal(1, CountRows("Season"));
        Assert.Equal("2026/2027", Form(category).Name);
        Assert.True(await category.CanLeaveAsync());
        Assert.Equal(1, CountRows("Season"));
    }

    [Fact]
    public async Task CanLeaveAsync_PeriodChanged_Saved()
    {
        Save(TestData.Season(2026));
        var category = Open();

        Form(category).Name = "Saison 2026/27";
        Form(category).StartDate = new DateTime(2026, 8, 1);
        Form(category).EndDate = new DateTime(2027, 7, 31);

        Assert.True(await category.CanLeaveAsync());
        var season = Load("Saison 2026/27");
        Assert.Equal((new DateOnly(2026, 8, 1), new DateOnly(2027, 7, 31)), (season.StartDate, season.EndDate));
    }

    [Fact]
    public async Task CanLeaveAsync_EndBeforeStart_ErrorAtEndDate()
    {
        Save(TestData.Season(2026));
        var category = Open();
        Form(category).EndDate = new DateTime(2026, 6, 30);

        Assert.False(await category.CanLeaveAsync());

        Assert.Null(Form(category).StartDateError);
        Assert.Equal("ValidationError.SeasonEndNotAfterStart", Form(category).EndDateError?.Get(_localizer));
        Assert.Equal(new DateOnly(2027, 6, 30), Load("2026/2027").EndDate);
    }

    [Fact]
    public async Task CanLeaveAsync_DatesAndNameEmpty_ErrorAtEveryField()
    {
        Save(TestData.Season(2026));
        var category = Open();
        Form(category).Name = "";
        Form(category).StartDate = null;
        Form(category).EndDate = null;

        Assert.False(await category.CanLeaveAsync());

        Assert.Equal("ValidationError.NameRequired", Form(category).NameError?.Get(_localizer));
        Assert.Equal("ValidationError.SeasonStartRequired", Form(category).StartDateError?.Get(_localizer));
        Assert.Equal("ValidationError.SeasonEndRequired", Form(category).EndDateError?.Get(_localizer));
    }

    [Fact]
    public void EndDate_ChangedAfterError_ErrorCleared()
    {
        Save(TestData.Season(2026));
        var category = Open();
        Form(category).EndDate = null;
        Form(category).Validate();

        Form(category).EndDate = new DateTime(2027, 6, 30);

        Assert.Null(Form(category).EndDateError);
    }

    [Fact]
    public async Task DeleteCommand_Confirmed_SeasonDeleted()
    {
        Save(TestData.Season(2026));
        _dialogs.Answer = messageBox => messageBox.Buttons.First(button => button.IsDestructive);
        var category = Open();

        await category.DeleteCommand.ExecuteAsync(null);

        Assert.Equal(0, CountRows("Season"));
        Assert.Empty(category.Items);
    }

    [Fact]
    public async Task DeleteCommand_LeaguesBelongToIt_NotDeletedAndExplained()
    {
        var season = TestData.Season(2026);
        var association = TestData.Association();
        Save(season, association, TestData.League(season, association), TestData.League(season, association));
        var category = Open();

        await category.DeleteCommand.ExecuteAsync(null);

        var messageBox = Assert.Single(_dialogs.Shown);
        Assert.Equal("SeasonForm.UsedByLeagues.Other", messageBox.Message.Get(_localizer));
        Assert.Equal(1, CountRows("Season"));
    }

    private SeasonsViewModel Open()
    {
        var category = new SeasonsViewModel(Database, _dialogs, _time);
        category.Load();
        return category;
    }

    private static SeasonFormViewModel Form(SeasonsViewModel category) => (SeasonFormViewModel)category.Form;

    private Season Load(string name)
    {
        using var session = Database.OpenSession();
        return session.Query<Season>().Single(season => season.Name == name);
    }
}
