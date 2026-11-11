using NHibernate.Linq;
using NinePins.Contracts;
using NinePins.Desktop.I18n;
using NinePins.Desktop.ViewModels;
using NinePins.Tests.MatchReports;
using NinePins.Tests.Persistence;

namespace NinePins.Tests.Desktop;

public class AssociationsViewModelTests : DatabaseTestBase
{
    private readonly FakeDialogs _dialogs = new();
    private readonly NoopLocalizer _localizer = new();

    [Fact]
    public void Load_Associations_SortedByNameFirstOpened()
    {
        Save(new Association("Thüringer Keglerverband e.V.", "TKV"), new Association("Bayerischer Kegelverband", "BKV"));

        var category = Open();

        Assert.Equal(["Bayerischer Kegelverband", "Thüringer Keglerverband e.V."], category.Items.Select(item => item.Title));
        Assert.Equal("BKV", category.Items[0].Subtitle);
        Assert.Same(category.Items[0], category.SelectedItem);
        Assert.Equal("Bayerischer Kegelverband", Form(category).Name);
        Assert.Equal("MasterDataView.ItemCount.Other", category.ItemCountText.Get(_localizer));
        category.SearchText = "TKV";
        Assert.Equal("MasterDataView.ItemCount.One", category.ItemCountText.Get(_localizer));
    }

    [Fact]
    public void Load_NoAssociations_NoEntry()
    {
        var category = Open();

        Assert.Empty(category.Items);
        Assert.False(category.HasEntry);
        Assert.True(category.IsEmpty);
        Assert.Null(category.EmptyListHint);
    }

    [Theory]
    [InlineData("thür", "Thüringer Keglerverband e.V.")]
    [InlineData("BKV", "Bayerischer Kegelverband")]
    public void SearchText_Part_FiltersTitleAndSubtitleIgnoringCase(string search, string expected)
    {
        Save(new Association("Thüringer Keglerverband e.V.", "TKV"), new Association("Bayerischer Kegelverband", "BKV"));
        var category = Open();

        category.SearchText = search;

        Assert.Equal([expected], category.Items.Select(item => item.Title));
    }

    [Fact]
    public void SearchText_NoMatch_NoMatchesHint()
    {
        Save(new Association("Testkegelverband"));
        var category = Open();

        category.SearchText = "xyz";

        Assert.Empty(category.Items);
        Assert.Equal("MasterDataView.NoMatches", category.EmptyListHint?.Get(_localizer));
        Assert.False(category.IsEmpty);
    }

    [Fact]
    public async Task SelectedItem_OtherEntryAfterChange_SavesAndOpensIt()
    {
        Save(new Association("A-Verband"), new Association("B-Verband"));
        var category = Open();
        Form(category).Abbreviation = "AV";

        category.SelectedItem = category.Items[1];
        await Task.Yield();

        Assert.Equal("B-Verband", Form(category).Name);
        Assert.Equal("AV", Load("A-Verband").Abbreviation);
        Assert.Equal("AV", category.Items[0].Subtitle);
    }

    [Fact]
    public async Task SelectedItem_InvalidInputCorrect_StaysOnEntry()
    {
        Save(new Association("A-Verband"), new Association("B-Verband"));
        var category = Open();
        Form(category).Name = "";

        category.SelectedItem = category.Items[1];
        await Task.Yield();

        Assert.Equal(category.Items[0], category.SelectedItem);
        Assert.NotNull(Form(category).NameError);
        Assert.Single(_dialogs.Shown);
    }

    [Fact]
    public async Task SelectedItem_InvalidInputDiscard_OpensOtherEntryUnsaved()
    {
        Save(new Association("A-Verband"), new Association("B-Verband"));
        _dialogs.Answer = messageBox => messageBox.Buttons.First(button => button.IsDestructive);
        var category = Open();
        Form(category).Name = "";

        category.SelectedItem = category.Items[1];
        await Task.Yield();

        Assert.Equal("B-Verband", Form(category).Name);
        Assert.NotNull(Load("A-Verband"));
    }

    [Fact]
    public async Task SelectedItem_OtherEntryWhileMessageOpenThenCorrect_StaysOnEntry()
    {
        Save(new Association("A-Verband"), new Association("B-Verband"), new Association("C-Verband"));
        var category = Open();
        var first = category.Items[0];
        Form(category).Name = "";
        var answer = new TaskCompletionSource<MessageBoxButton>();
        _dialogs.PendingAnswer = answer;

        category.SelectedItem = category.Items[1];
        category.SelectedItem = category.Items[2];
        answer.SetResult(_dialogs.Shown[0].Buttons.First(button => button.IsDefault));
        await Task.Yield();

        Assert.Same(first, category.SelectedItem);
        Assert.Equal("", Form(category).Name);
        Assert.Single(_dialogs.Shown);
    }

    [Fact]
    public async Task SelectedItem_OtherEntryWhileMessageOpenThenDiscard_FirstChoiceOpened()
    {
        Save(new Association("A-Verband"), new Association("B-Verband"), new Association("C-Verband"));
        var category = Open();
        Form(category).Name = "";
        var answer = new TaskCompletionSource<MessageBoxButton>();
        _dialogs.PendingAnswer = answer;

        category.SelectedItem = category.Items[1];
        category.SelectedItem = category.Items[2];
        answer.SetResult(_dialogs.Shown[0].Buttons.First(button => button.IsDestructive));
        await Task.Yield();

        Assert.Equal("B-Verband", Form(category).Name);
        Assert.Equal("B-Verband", category.SelectedItem?.Title);
        Assert.Single(_dialogs.Shown);
    }

    [Fact]
    public async Task NewCommand_Execute_NewEntryWithDefaultChecklist()
    {
        var category = Open();

        await category.NewCommand.ExecuteAsync(null);

        Assert.True(category.IsNew);
        Assert.Same(MasterDataListItem.NewEntry, category.SelectedItem);
        Assert.Equal(DefaultChecklist.ItemTexts, Form(category).Checklist.Select(row => row.Text));
        Assert.Equal("AssociationForm.New", Form(category).Heading.Get(_localizer));
    }

    [Fact]
    public async Task NewCommand_Execute_NewEntryOnTopTitledLikeTheForm()
    {
        Save(new Association("Bayerischer Kegelverband", "BKV"));
        var category = Open();

        await category.NewCommand.ExecuteAsync(null);
        category.SearchText = "xyz";

        Assert.Same(MasterDataListItem.NewEntry, Assert.Single(category.Items));
        Assert.Same(MasterDataListItem.NewEntry, category.SelectedItem);
        Assert.Equal("MasterDataView.NoMatches", category.EmptyListHint?.Get(_localizer));
        Assert.Equal("MasterDataView.ItemCount.Other", category.ItemCountText.Get(_localizer));
        Assert.Equal("AssociationForm.New", category.NewEntryTitle?.Get(_localizer));
        var changes = new List<string?>();
        category.PropertyChanged += (_, e) => changes.Add(e.PropertyName);
        Form(category).Name = "Thüringer Keglerverband e.V.";
        Assert.Contains(nameof(category.NewEntryTitle), changes);
        Assert.Equal("Thüringer Keglerverband e.V.", category.NewEntryTitle?.Get(_localizer));
    }

    [Fact]
    public async Task CreateCommand_Valid_StoredAndSelectedInList()
    {
        Save(new Association("Bayerischer Kegelverband", "BKV"));
        var category = Open();
        Assert.False(category.CreateCommand.CanExecute(null));
        await category.NewCommand.ExecuteAsync(null);
        Assert.True(category.CreateCommand.CanExecute(null));
        Form(category).Name = "Thüringer Keglerverband e.V.";

        await category.CreateCommand.ExecuteAsync(null);

        Assert.False(category.IsNew);
        Assert.Equal(["Bayerischer Kegelverband", "Thüringer Keglerverband e.V."], category.Items.Select(item => item.Title));
        Assert.Equal("Thüringer Keglerverband e.V.", category.SelectedItem?.Title);
        Assert.Equal(category.SelectedItem?.Id, category.EditingId);
        Assert.False(category.CreateCommand.CanExecute(null));
        Assert.Empty(_dialogs.Shown);
        Assert.Single(Query<Association>(), association => association.Name == "Thüringer Keglerverband e.V.");
    }

    [Fact]
    public async Task CreateCommand_Invalid_ErrorsShownAndStillNew()
    {
        var category = Open();
        await category.NewCommand.ExecuteAsync(null);

        await category.CreateCommand.ExecuteAsync(null);

        var messageBox = Assert.Single(_dialogs.Shown);
        Assert.Equal(MessageBoxKind.Warning, messageBox.Kind);
        Assert.Equal("MasterDataView.CannotCreate", messageBox.Title.Get(_localizer));
        Assert.StartsWith("MasterDataView.CannotCreateText", messageBox.Message.Get(_localizer), StringComparison.Ordinal);
        Assert.NotNull(Form(category).NameError);
        Assert.True(category.IsNew);
        Assert.Same(MasterDataListItem.NewEntry, category.SelectedItem);
        Assert.Empty(Query<Association>());
    }

    [Fact]
    public async Task DeleteCommand_NewEntry_DiscardedAndRemovedFromList()
    {
        Save(new Association("Bayerischer Kegelverband", "BKV"));
        var category = Open();
        await category.NewCommand.ExecuteAsync(null);

        await category.DeleteCommand.ExecuteAsync(null);

        Assert.False(category.IsNew);
        Assert.Equal(["Bayerischer Kegelverband"], category.Items.Select(item => item.Title));
        Assert.Same(category.Items[0], category.SelectedItem);
    }

    [Fact]
    public async Task CanLeaveAsync_NewEntryUntouched_NothingStored()
    {
        var category = Open();
        await category.NewCommand.ExecuteAsync(null);

        Assert.True(await category.CanLeaveAsync());

        Assert.Empty(Query<Association>());
        Assert.Empty(_dialogs.Shown);
    }

    [Fact]
    public async Task CanLeaveAsync_NewEntryEntered_StoredWithChecklistAndListed()
    {
        var category = Open();
        await category.NewCommand.ExecuteAsync(null);
        Form(category).Name = "Testkegelverband";

        Assert.True(await category.CanLeaveAsync());

        var association = Load("Testkegelverband");
        Assert.Equal(DefaultChecklist.ItemTexts, association.ChecklistItems.Select(item => item.Text));
        Assert.False(category.IsNew);
        Assert.Equal(association.Id, category.EditingId);
        Assert.Equal(category.Items.Single(), category.SelectedItem);
    }

    [Fact]
    public async Task CanLeaveAsync_ChecklistEdited_ItemsChangedRemovedAddedAndMoved()
    {
        var stored = new Association("Testkegelverband");
        stored.AddChecklistItem("A");
        stored.AddChecklistItem("B");
        stored.AddChecklistItem("C");
        Save(stored);
        var category = Open();
        var form = Form(category);
        form.Checklist[0].Text = "A2";
        form.RemoveChecklistItemCommand.Execute(form.Checklist[1]);
        form.AddChecklistItemCommand.Execute(null);
        form.Checklist[2].Text = "D";
        form.MoveChecklistItemUpCommand.Execute(form.Checklist[2]);

        Assert.True(await category.CanLeaveAsync());

        var association = Load("Testkegelverband");
        Assert.Equal(["A2", "D", "C"], association.ChecklistItems.Select(item => item.Text));
        Assert.Equal([1, 2, 3], association.ChecklistItems.Select(item => item.Number));
        Assert.Equal(stored.ChecklistItems[0].Id, association.ChecklistItems[0].Id);
    }

    [Fact]
    public async Task CanLeaveAsync_EmptyChecklistItem_ErrorAtItem()
    {
        Save(new Association("Testkegelverband"));
        var category = Open();
        Form(category).AddChecklistItemCommand.Execute(null);

        Assert.False(await category.CanLeaveAsync());

        Assert.Equal("ValidationError.ChecklistItemTextRequired", Form(category).Checklist[0].TextError?.Get(_localizer));
    }

    [Fact]
    public async Task DeleteCommand_Confirmed_DeletedWithChecklistAndNextOpened()
    {
        var first = new Association("A-Verband");
        first.AddChecklistItem("Protest");
        Save(first, new Association("B-Verband"));
        _dialogs.Answer = messageBox => messageBox.Buttons.First(button => button.IsDestructive);
        var category = Open();

        await category.DeleteCommand.ExecuteAsync(null);

        Assert.Equal(["B-Verband"], Query<Association>().Select(association => association.Name));
        Assert.Empty(Query<ChecklistTemplateItem>());
        Assert.Equal("B-Verband", Form(category).Name);
    }

    [Fact]
    public async Task DeleteCommand_Cancelled_Kept()
    {
        Save(new Association("A-Verband"));
        var category = Open();

        await category.DeleteCommand.ExecuteAsync(null);

        Assert.Equal(MessageBoxKind.Question, Assert.Single(_dialogs.Shown).Kind);
        Assert.Single(Query<Association>());
    }

    [Fact]
    public async Task DeleteCommand_LeaguesBelongToIt_NotDeletedAndExplained()
    {
        var association = new Association("A-Verband");
        var season = Season.CreateSportsYear(2026);
        Save(association, season, DefaultLeague.CreateFriendlyMatch(season, association));
        var category = Open();

        await category.DeleteCommand.ExecuteAsync(null);

        var messageBox = Assert.Single(_dialogs.Shown);
        Assert.Equal(MessageBoxKind.Information, messageBox.Kind);
        Assert.Equal(
            string.Join(Environment.NewLine, "AssociationForm.UsedByLeagues.One", "AssociationForm.CannotDeleteHint"),
            messageBox.Message.Get(_localizer));
        Assert.Single(Query<Association>());
    }

    [Fact]
    public async Task DeleteCommand_ChecklistOfReportAfterLeagueMoved_NotDeletedAndExplained()
    {
        // the report keeps the checklist of its former association until its master data are refreshed
        var data = new MatchReportTestData();
        var report = data.CreateReport();
        var other = new Association("B-Verband");
        Save([data.Association, other, data.HostClub, data.GuestClub, data.Season, data.League, .. data.HostPlayers, .. data.GuestPlayers, data.HostTeam, data.GuestTeam, report]);
        InTransaction(session => session.Get<League>(data.League.Id).Association = session.Get<Association>(other.Id));
        var category = Open();
        category.SelectedItem = category.Items.Single(item => item.Id == data.Association.Id);
        await Task.Yield();

        await category.DeleteCommand.ExecuteAsync(null);

        var messageBox = Assert.Single(_dialogs.Shown);
        Assert.Equal(
            string.Join(Environment.NewLine, "AssociationForm.UsedByReports.One", "AssociationForm.CannotDeleteHint"),
            messageBox.Message.Get(_localizer));
        Assert.Equal(2, CountRows("Association"));
    }

    [Fact]
    public async Task DeleteCommand_NewEntry_Discarded()
    {
        Save(new Association("A-Verband"));
        var category = Open();
        await category.NewCommand.ExecuteAsync(null);
        Form(category).Name = "Neu";

        await category.DeleteCommand.ExecuteAsync(null);

        Assert.False(category.IsNew);
        Assert.Equal("A-Verband", Form(category).Name);
        Assert.Single(Query<Association>());
        Assert.Empty(_dialogs.Shown);
    }

    [Fact]
    public void CanArchive_Associations_NotArchived()
    {
        Assert.False(Open().CanArchive);
    }

    private AssociationsViewModel Open()
    {
        var category = new AssociationsViewModel(Database, _dialogs);
        category.Load();
        return category;
    }

    private static AssociationFormViewModel Form(AssociationsViewModel category) => (AssociationFormViewModel)category.Form;

    private Association Load(string name)
    {
        using var session = Database.OpenSession();
        var association = session.Query<Association>().Single(a => a.Name == name);
        NHibernate.NHibernateUtil.Initialize(association.ChecklistItems);
        return association;
    }

    private List<T> Query<T>()
    {
        using var session = Database.OpenSession();
        return session.Query<T>().ToList();
    }
}
