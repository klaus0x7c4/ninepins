using NHibernate.Linq;
using NinePins.Contracts;
using NinePins.Desktop.I18n;
using NinePins.Desktop.ViewModels;
using NinePins.Tests.Persistence;

namespace NinePins.Tests.Desktop;

/// <remarks>
/// the database contains the age groups seeded by the migration SeedAgeGroups, e.g. "Senioren A" (male,
/// 50–59) and "Senioren C" (male, from 70)
/// </remarks>
public class AgeGroupsViewModelTests : DatabaseTestBase
{
    private readonly FakeDialogs _dialogs = new();
    private readonly NoopLocalizer _localizer = new();

    [Fact]
    public void Load_SeededAgeGroups_SortedByGenderAndAge()
    {
        var category = Open();

        Assert.Equal(16, category.Items.Count);
        Assert.Equal("Jugend U10", category.Items[0].Title);
        Assert.Equal("Gender.Female · AgeGroupForm.AgeRange.UpTo", category.Items[0].Subtitle);
        Assert.Equal("Seniorinnen C", category.Items[7].Title);
        Assert.Equal("Gender.Female · AgeGroupForm.AgeRange.From", category.Items[7].Subtitle);
        Assert.Equal("Jugend U10", category.Items[8].Title);
        Assert.Equal("Senioren A", category.Items[13].Title);
        Assert.Equal("Gender.Male · AgeGroupForm.AgeRange.Between", category.Items[13].Subtitle);
        Assert.Equal("AgeGroupForm.Search", category.SearchPlaceholder.Get(_localizer));
    }

    [Fact]
    public void Select_AgeGroup_FormShowsValues()
    {
        var category = Open();

        category.SelectedItem = category.Items.Single(item => item.Title == "Senioren A");

        var form = Form(category);
        Assert.Equal(("Senioren A", Gender.Male, 50m, 59m), (form.Name, form.Gender?.Value, form.MinimumAge, form.MaximumAge));
        Assert.Null(form.ValidFrom);
        Assert.False(form.HasChanges);
    }

    [Fact]
    public async Task CanLeaveAsync_ValidityEnded_SavedAndShownInList()
    {
        var category = Open();
        category.SelectedItem = category.Items.Single(item => item.Title == "Senioren A");
        await Task.Yield();

        Form(category).ValidUntil = new DateTime(2026, 6, 30);

        Assert.True(await category.CanLeaveAsync());
        var stored = Load("Senioren A");
        Assert.Equal(new DateOnly(2026, 6, 30), stored.ValidUntil);
        Assert.Equal("Gender.Male · AgeGroupForm.AgeRange.Between · AgeGroupForm.Validity.Until",
            category.Items.Single(item => item.Title == "Senioren A").Subtitle);
    }

    [Fact]
    public async Task CanLeaveAsync_NewAgeGroupFollowingEndedOne_Saved()
    {
        Update("Senioren A", ageGroup => ageGroup.SetValidity(null, new DateOnly(2026, 6, 30)));
        var category = Open();
        await category.NewCommand.ExecuteAsync(null);
        var form = Form(category);

        form.Name = "Senioren A (neu)";
        form.Gender = Choice<Gender>.For(Gender.Male);
        form.MinimumAge = 50;
        form.MaximumAge = 59;
        form.ValidFrom = new DateTime(2026, 7, 1);

        Assert.True(await category.CanLeaveAsync());
        var stored = Load("Senioren A (neu)");
        Assert.Equal((50, 59, new DateOnly(2026, 7, 1)), (stored.MinimumAge, stored.MaximumAge, stored.ValidFrom));
    }

    [Fact]
    public async Task CanLeaveAsync_OverlapsOtherAgeGroup_ErrorAtAgeRangeAndNotSaved()
    {
        var category = Open();
        category.SelectedItem = category.Items.Single(item => item.Title == "Senioren A");
        await Task.Yield();

        Form(category).MaximumAge = 65;

        Assert.False(await category.CanLeaveAsync());
        Assert.Equal("ValidationError.AgeGroupOverlaps", Form(category).AgeRangeError?.Get(_localizer));
        Assert.Equal(59, Load("Senioren A").MaximumAge);
    }

    [Fact]
    public async Task CanLeaveAsync_NewAgeGroupIncomplete_ErrorsAtFields()
    {
        var category = Open();
        await category.NewCommand.ExecuteAsync(null);
        var form = Form(category);
        form.MinimumAge = 30;
        form.MaximumAge = 20;
        form.ValidFrom = new DateTime(2027, 1, 1);
        form.ValidUntil = new DateTime(2026, 1, 1);

        Assert.False(await category.CanLeaveAsync());

        Assert.Equal("ValidationError.NameRequired", form.NameError?.Get(_localizer));
        Assert.Equal("ValidationError.AgeGroupGenderRequired", form.GenderError?.Get(_localizer));
        Assert.Equal("ValidationError.AgeRangeInvalid", form.AgeRangeError?.Get(_localizer));
        Assert.Equal("ValidationError.ValidityRangeInvalid", form.ValidityError?.Get(_localizer));
    }

    [Fact]
    public async Task DeleteCommand_Confirmed_AgeGroupDeleted()
    {
        _dialogs.Answer = messageBox => messageBox.Buttons.First(button => button.IsDestructive);
        var category = Open();

        await category.DeleteCommand.ExecuteAsync(null);

        Assert.Equal(15, CountRows("AgeGroup"));
        Assert.Equal("AgeGroupForm.DeleteQuestion", Assert.Single(_dialogs.Shown).Message.Get(_localizer));
    }

    private AgeGroupsViewModel Open()
    {
        var category = new AgeGroupsViewModel(Database, _dialogs, _localizer);
        category.Load();
        return category;
    }

    private static AgeGroupFormViewModel Form(AgeGroupsViewModel category) => (AgeGroupFormViewModel)category.Form;

    private AgeGroup Load(string name)
    {
        using var session = Database.OpenSession();
        return session.Query<AgeGroup>().Single(ageGroup => ageGroup.Name == name);
    }

    private void Update(string name, Action<AgeGroup> change)
    {
        using var session = Database.OpenSession();
        using var transaction = session.BeginTransaction();
        change(session.Query<AgeGroup>().Single(ageGroup => ageGroup.Name == name && ageGroup.Gender == Gender.Male));
        transaction.Commit();
    }
}
