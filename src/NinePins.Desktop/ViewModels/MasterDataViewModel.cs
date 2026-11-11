using CommunityToolkit.Mvvm.ComponentModel;
using NinePins.Desktop.I18n;
using NinePins.Desktop.Infrastructure;

namespace NinePins.Desktop.ViewModels;

/// <summary>
/// master data page: navigation rail with the categories, list and form of the selected category
/// (master-detail, ADR-0016); the form is saved when the category or the page is left
/// </summary>
public sealed partial class MasterDataViewModel : PageViewModel
{
    private static readonly ILocalizable PageTitle = new Localized("MasterDataView.Title");

    private readonly IReadOnlyDictionary<MasterDataCategory, Func<MasterDataCategoryViewModel>> _categoryFactories;

    /// <summary>
    /// set while the selection is set by code after the user's change was cancelled or ignored
    /// </summary>
    private bool _revertingSelection;

    /// <summary>
    /// set while a category change waits for the shown category to be left (e.g. the unsaved-changes
    /// message is open); further changes meanwhile are ignored
    /// </summary>
    private bool _changingCategory;

    public MasterDataViewModel(
        Func<PlayersViewModel> players,
        Func<TeamsViewModel> teams,
        Func<ClubsViewModel> clubs,
        Func<LeaguesViewModel> leagues,
        Func<SeasonsViewModel> seasons,
        Func<AssociationsViewModel> associations,
        Func<AgeGroupsViewModel> ageGroups)
    {
        ArgumentNullException.ThrowIfNull(players);
        ArgumentNullException.ThrowIfNull(teams);
        ArgumentNullException.ThrowIfNull(clubs);
        ArgumentNullException.ThrowIfNull(leagues);
        ArgumentNullException.ThrowIfNull(seasons);
        ArgumentNullException.ThrowIfNull(associations);
        ArgumentNullException.ThrowIfNull(ageGroups);

        _categoryFactories = new Dictionary<MasterDataCategory, Func<MasterDataCategoryViewModel>>
        {
            [MasterDataCategory.Players] = players,
            [MasterDataCategory.Teams] = teams,
            [MasterDataCategory.Clubs] = clubs,
            [MasterDataCategory.Leagues] = leagues,
            [MasterDataCategory.Seasons] = seasons,
            [MasterDataCategory.Associations] = associations,
            [MasterDataCategory.AgeGroups] = ageGroups,
        };
        SelectedCategory = Categories[0];
    }

    public override ILocalizable Title => PageTitle;

    /// <summary>
    /// the selected category, e.g. "Players" in "Master data: Players"
    /// </summary>
    public override ILocalizable Subtitle => new Localized($"{nameof(MasterDataCategory)}.{SelectedCategory.Category}");

    public IReadOnlyList<MasterDataCategoryItem> Categories => MasterDataCategoryItem.All;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Subtitle))]
    public partial MasterDataCategoryItem SelectedCategory { get; set; }

    /// <summary>
    /// list and form of the selected category; null until the page is shown
    /// </summary>
    [ObservableProperty]
    public partial MasterDataCategoryViewModel? CurrentCategory { get; private set; }

    protected internal override void OnNavigatedTo() => ShowCategory(SelectedCategory);

    protected internal override Task<bool> OnNavigatingFromAsync() =>
        CurrentCategory?.CanLeaveAsync() ?? Task.FromResult(true);

    partial void OnSelectedCategoryChanged(MasterDataCategoryItem oldValue, MasterDataCategoryItem newValue)
    {
        // oldValue is null when the first category is set in the constructor
        if (!_revertingSelection && !_changingCategory && oldValue is not null)
        {
            ChangeCategoryAsync(oldValue, newValue).ReportErrors();
        }
    }

    private async Task ChangeCategoryAsync(MasterDataCategoryItem previous, MasterDataCategoryItem selected)
    {
        var canLeave = true;
        if (CurrentCategory is { } current)
        {
            _changingCategory = true;
            try
            {
                canLeave = await current.CanLeaveAsync();
            }
            finally
            {
                _changingCategory = false;
            }
        }

        if (canLeave)
        {
            ShowCategory(selected);
        }

        // stays in the category with the errors; also undoes an ignored change made in the meantime
        _revertingSelection = true;
        try
        {
            SelectedCategory = canLeave ? selected : previous;
        }
        finally
        {
            _revertingSelection = false;
        }
    }

    private void ShowCategory(MasterDataCategoryItem item)
    {
        CurrentCategory = _categoryFactories[item.Category]();
        CurrentCategory.Load();
    }
}
