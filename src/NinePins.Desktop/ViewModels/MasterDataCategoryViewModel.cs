using System.Collections.ObjectModel;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using NHibernate;
using NinePins.Contracts;
using NinePins.Contracts.Validation;
using NinePins.Desktop.I18n;
using NinePins.Desktop.Infrastructure;
using NinePins.NHib;

namespace NinePins.Desktop.ViewModels;

/// <summary>
/// list and form of one master data category (master-detail, ADR-0016): search, new entry, delete
/// unreferenced entries (ADR-0015); the form is saved when it is left – another entry, another
/// category, another page or closing the window – each save in a short session (ADR-0014). A new entry
/// stands on top of the list until it is created with *Create* (or saved when it is left).
/// </summary>
/// <remarks>
/// derived classes only know their entity: they fill the list, load, check, save and delete it
/// </remarks>
public abstract partial class MasterDataCategoryViewModel : ViewModelBase
{
    private static readonly ILocalizable CannotDeleteTitle = new Localized("MasterDataView.CannotDelete");
    private static readonly ILocalizable DeleteTitle = new Localized("MasterDataView.DeleteTitle");
    private static readonly ILocalizable ArchiveTitle = new Localized("MasterDataView.ArchiveTitle");
    private static readonly ILocalizable CannotCreateTitle = new Localized("MasterDataView.CannotCreate");
    private static readonly ILocalizable NoMatchesText = new Localized("MasterDataView.NoMatches");
    private static readonly ILocalizable AllArchivedText = new Localized("MasterDataView.AllArchived");

    private readonly Database _database;
    private readonly IDialogService _dialogs;
    private readonly TimeProvider? _archiveTime;
    private List<MasterDataListItem> _allItems = [];

    /// <summary>
    /// set while the list or the selection is changed by code, so the change is no user selection
    /// </summary>
    private bool _updatingSelection;

    /// <summary>
    /// set while a selection by the user waits for the shown entry to be left (e.g. the unsaved-changes
    /// message is open); further selections meanwhile are ignored
    /// </summary>
    private bool _selecting;

    /// <summary>
    /// the form is observed for <see cref="NewEntryTitle"/>; subscribed on the first new entry, as the form of
    /// the derived class does not exist yet in this constructor
    /// </summary>
    private bool _formObserved;

    /// <param name="archiveTime">the clock for archiving (players, teams, clubs; ADR-0015); null: the entries of
    /// the category are not archived</param>
    protected MasterDataCategoryViewModel(Database database, IDialogService dialogs, TimeProvider? archiveTime = null)
    {
        ArgumentNullException.ThrowIfNull(database);
        ArgumentNullException.ThrowIfNull(dialogs);

        _database = database;
        _dialogs = dialogs;
        _archiveTime = archiveTime;
    }

    /// <summary>
    /// the entries are archived instead of deleted once they are referenced (ADR-0015): *Show archived* and
    /// *Archive* / *Restore* are offered
    /// </summary>
    public bool CanArchive => _archiveTime is not null;

    /// <summary>
    /// the list also shows the archived entries
    /// </summary>
    [ObservableProperty]
    public partial bool ShowArchived { get; set; }

    /// <summary>
    /// the stored entry shown in the form is archived: *Restore* instead of *Archive*
    /// </summary>
    public bool IsEditingArchived => !IsNew && EditingId is { } id && _allItems.Find(item => item.Id == id)?.IsArchived == true;

    /// <summary>
    /// "Search associations…"
    /// </summary>
    public abstract ILocalizable SearchPlaceholder { get; }

    /// <summary>
    /// the form of the entry, shown by the view found by the ViewLocator
    /// </summary>
    public abstract ViewModelBase Form { get; }

    /// <summary>
    /// the entries matching <see cref="SearchText"/>, in the order of <see cref="Sort"/>
    /// </summary>
    public ObservableCollection<MasterDataListItem> Items { get; } = [];

    /// <summary>
    /// "3 entries" below the search box
    /// </summary>
    public ILocalizable ItemCountText => new LocalizedPlural("MasterDataView.ItemCount", Items.Count(item => !item.IsNew));

    /// <summary>
    /// title of the new entry in the list: the heading of the form, e.g. "New player" or the entered name
    /// </summary>
    public ILocalizable? NewEntryTitle => (Form as IMasterDataForm)?.Heading;

    /// <summary>
    /// shown instead of the list if stored entries are hidden: none matches the search, or all are archived and
    /// archived entries are not shown; null if the list shows entries or the category has none
    /// </summary>
    public ILocalizable? EmptyListHint
    {
        get
        {
            if (_allItems.Count == 0 || Items.Any(item => !item.IsNew))
            {
                return null;
            }

            return string.IsNullOrWhiteSpace(SearchText) ? AllArchivedText : NoMatchesText;
        }
    }

    /// <summary>
    /// the category has no entries, neither stored nor new
    /// </summary>
    public bool IsEmpty => _allItems.Count == 0 && !IsNew;

    [ObservableProperty]
    public partial string? SearchText { get; set; }

    [ObservableProperty]
    public partial MasterDataListItem? SelectedItem { get; set; }

    /// <summary>
    /// the form shows a new entry that is not stored yet
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasEntry), nameof(IsEditingArchived), nameof(IsEmpty))]
    [NotifyCanExecuteChangedFor(nameof(CreateCommand))]
    public partial bool IsNew { get; private set; }

    /// <summary>
    /// id of the stored entry shown in the form; null for a new entry or no entry
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasEntry), nameof(IsEditingArchived))]
    public partial Guid? EditingId { get; private set; }

    /// <summary>
    /// whether the form shows an entry (otherwise the category has no entries yet)
    /// </summary>
    public bool HasEntry => IsNew || EditingId is not null;

    /// <summary>
    /// loads the list and shows the first entry
    /// </summary>
    public void Load()
    {
        ReloadList();
        OpenFirst();
    }

    /// <summary>
    /// saves the form; if it cannot be saved, asks whether to correct the input (stay) or to discard the
    /// changes (leave)
    /// </summary>
    /// <returns>false if the form has to stay</returns>
    public async Task<bool> CanLeaveAsync()
    {
        if (!HasEntry || !FormHasChanges)
        {
            return true;
        }

        var errors = ValidateForm();
        if (errors.Count == 0 && TrySave() is { } saveError)
        {
            errors = [saveError];
        }
        if (errors.Count == 0)
        {
            return true;
        }

        var messageBox = new UnsavedChangesMessageBox(errors);
        if (await _dialogs.ShowAsync(messageBox.ViewModel) != messageBox.Discard)
        {
            return false;
        }

        if (IsNew)
        {
            IsNew = false;
            OpenFirst();
        }
        else
        {
            Open(EditingId!.Value);
        }
        return true;
    }

    // ---- hooks of the derived classes; each gets a session of its own ----

    /// <summary>
    /// all entries of the category
    /// </summary>
    protected abstract IEnumerable<MasterDataListItem> QueryItems(ISession session);

    /// <summary>
    /// shows the entry <paramref name="id"/> in the form; null: a new entry with its presets
    /// </summary>
    protected abstract void LoadForm(ISession session, Guid? id);

    /// <summary>
    /// whether the form differs from the entry loaded last
    /// </summary>
    protected abstract bool FormHasChanges { get; }

    /// <summary>
    /// checks the form with the rules of the entity and shows the errors at the fields
    /// </summary>
    protected abstract IReadOnlyList<ILocalizable> ValidateForm();

    /// <summary>
    /// stores the form as entry <paramref name="id"/> (null: a new entry); the form is valid
    /// </summary>
    /// <returns>the id of the stored entry</returns>
    protected abstract Guid SaveForm(ISession session, Guid? id);

    /// <summary>
    /// marks the form as saved; called after the transaction of <see cref="SaveForm"/> was committed
    /// </summary>
    protected abstract void AcceptFormChanges();

    /// <summary>
    /// why the entry cannot be deleted, e.g. "Used by 3 clubs."; null if it can be deleted
    /// </summary>
    protected abstract ILocalizable? GetDeleteBlocker(ISession session, Guid id);

    /// <summary>
    /// "Delete the association …?"
    /// </summary>
    protected abstract ILocalizable GetDeleteQuestion(MasterDataListItem item);

    protected abstract void Delete(ISession session, Guid id);

    /// <summary>
    /// loads the entry to archive or restore; only called if <see cref="CanArchive"/>
    /// </summary>
    protected virtual IArchivable LoadArchivable(ISession session, Guid id) =>
        throw new NotSupportedException("The entries of this category are not archived.");

    /// <summary>
    /// order of the list; by default by title
    /// </summary>
    protected virtual IEnumerable<MasterDataListItem> Sort(IEnumerable<MasterDataListItem> items) =>
        items.OrderBy(item => item.Title, StringComparer.Create(CultureInfo.CurrentCulture, ignoreCase: true));

    partial void OnSearchTextChanged(string? value) => ApplyFilter();

    // shows or removes the new entry on top of the list
    partial void OnIsNewChanged(bool value) => ApplyFilter();

    partial void OnShowArchivedChanged(bool value)
    {
        ApplyFilter();
        // the archived entry is no longer in the list; with changes it stays open until it is left
        if (!value && IsEditingArchived && !FormHasChanges)
        {
            OpenFirst();
        }
    }

    partial void OnSelectedItemChanged(MasterDataListItem? oldValue, MasterDataListItem? newValue)
    {
        if (!_updatingSelection && !_selecting && newValue is { IsNew: false })
        {
            SelectAsync(oldValue, newValue).ReportErrors();
        }
    }

    [RelayCommand]
    private async Task NewAsync()
    {
        if (!await CanLeaveAsync())
        {
            return;
        }

        using (var session = _database.OpenSession())
        {
            LoadForm(session, null);
        }
        if (!_formObserved && Form is IMasterDataForm)
        {
            Form.PropertyChanged += (_, e) =>
            {
                if (e.PropertyName == nameof(IMasterDataForm.Heading))
                {
                    OnPropertyChanged(nameof(NewEntryTitle));
                }
            };
            _formObserved = true;
        }
        OnPropertyChanged(nameof(NewEntryTitle));

        EditingId = null;
        IsNew = true;
    }

    /// <summary>
    /// stores the new entry; it then appears in the list at its place and stays selected. Input that cannot be
    /// saved is marked at the fields and listed in a message.
    /// </summary>
    [RelayCommand(CanExecute = nameof(IsNew))]
    private async Task CreateAsync()
    {
        var errors = ValidateForm();
        if (errors.Count == 0 && TrySave() is { } saveError)
        {
            errors = [saveError];
        }
        if (errors.Count == 0)
        {
            return;
        }

        var message = new LocalizedLines();
        message.Add("MasterDataView.CannotCreateText");
        foreach (var error in errors)
        {
            message.Add(new LocalizedJoin(string.Empty, [new NotLocalized("• "), error]));
        }
        await _dialogs.ShowAsync(new MessageBoxViewModel(MessageBoxKind.Warning, CannotCreateTitle, message, [MessageBoxButton.Ok()]));
    }

    /// <summary>
    /// deletes the entry after a confirmation, if nothing refers to it; a new entry is only discarded
    /// </summary>
    [RelayCommand]
    private async Task DeleteAsync()
    {
        if (IsNew)
        {
            IsNew = false;
            OpenFirst();
            return;
        }
        if (EditingId is not { } id || _allItems.Find(item => item.Id == id) is not { } item)
        {
            return;
        }

        ILocalizable? blocker;
        using (var session = _database.OpenSession())
        {
            blocker = GetDeleteBlocker(session, id);
        }
        if (blocker is not null)
        {
            if (CanArchive)
            {
                var lines = new LocalizedLines();
                lines.Add(blocker);
                lines.Add("MasterDataView.ArchiveInsteadHint");
                blocker = lines;
            }
            await _dialogs.ShowAsync(new MessageBoxViewModel(MessageBoxKind.Information, CannotDeleteTitle, blocker, [MessageBoxButton.Ok()]));
            return;
        }

        var delete = new MessageBoxButton(new Localized("MasterDataView.Delete")) { IsDestructive = true };
        var cancel = new MessageBoxButton(new Localized("Common.Cancel")) { IsDefault = true, IsCancel = true };
        if (await _dialogs.ShowAsync(new MessageBoxViewModel(MessageBoxKind.Question, DeleteTitle, GetDeleteQuestion(item), [delete, cancel])) != delete)
        {
            return;
        }

        try
        {
            using var session = _database.OpenSession();
            using var transaction = session.BeginTransaction();
            Delete(session, id);
            transaction.Commit();
        }
        catch (DomainValidationException exception)
        {
            // referenced meanwhile (the safety net of ADR-0015)
            await _dialogs.ShowAsync(new MessageBoxViewModel(MessageBoxKind.Warning, CannotDeleteTitle, exception.ToLocalizable(), [MessageBoxButton.Ok()]));
            return;
        }

        EditingId = null;
        ReloadList();
        OpenFirst();
    }

    /// <summary>
    /// archives the entry after a confirmation or restores an archived one (ADR-0015); changes of the form
    /// are saved first. An archived entry leaves the list unless *Show archived* is on.
    /// </summary>
    [RelayCommand]
    private async Task ArchiveAsync()
    {
        if (!CanArchive || IsNew || EditingId is not { } id || !await CanLeaveAsync())
        {
            return;
        }
        if (EditingId != id || _allItems.Find(item => item.Id == id) is not { } item)
        {
            // the changes were discarded and another entry is shown
            return;
        }

        var archive = !item.IsArchived;
        if (archive)
        {
            var confirm = new MessageBoxButton(new Localized("MasterDataView.Archive")) { IsDefault = true };
            var cancel = new MessageBoxButton(new Localized("Common.Cancel")) { IsCancel = true };
            var question = new MessageBoxViewModel(MessageBoxKind.Question, ArchiveTitle,
                new Localized("MasterDataView.ArchiveQuestion", item.Title), [confirm, cancel]);
            if (await _dialogs.ShowAsync(question) != confirm)
            {
                return;
            }
        }

        using (var session = _database.OpenSession())
        using (var transaction = session.BeginTransaction())
        {
            var entry = LoadArchivable(session, id);
            if (archive)
            {
                entry.Archive(_archiveTime!.GetUtcNow().UtcDateTime);
            }
            else
            {
                entry.Restore();
            }
            transaction.Commit();
        }

        ReloadList();
        if (archive && !ShowArchived)
        {
            OpenFirst();
        }
    }

    private async Task SelectAsync(MasterDataListItem? previous, MasterDataListItem selected)
    {
        if (!IsNew && selected.Id == EditingId)
        {
            return;
        }

        bool canLeave;
        _selecting = true;
        try
        {
            canLeave = await CanLeaveAsync();
        }
        finally
        {
            _selecting = false;
        }

        // sets the selection also back from an ignored selection made in the meantime
        if (!canLeave)
        {
            // stay on the entry with the errors
            SetSelection(previous);
            return;
        }

        Open(selected.Id);
        SetSelection(_allItems.Find(item => item.Id == selected.Id));
    }

    private void Open(Guid id)
    {
        using (var session = _database.OpenSession())
        {
            LoadForm(session, id);
        }
        IsNew = false;
        EditingId = id;
    }

    private void OpenFirst()
    {
        if (Items.FirstOrDefault(item => !item.IsNew) is { } first)
        {
            Open(first.Id);
            SetSelection(first);
        }
        else
        {
            EditingId = null;
            SetSelection(null);
        }
    }

    /// <returns>the error detected when saving, e.g. a unique pass number; null if saved</returns>
    private ILocalizable? TrySave()
    {
        try
        {
            Guid id;
            using (var session = _database.OpenSession())
            using (var transaction = session.BeginTransaction())
            {
                id = SaveForm(session, IsNew ? null : EditingId);
                transaction.Commit();
            }
            AcceptFormChanges();

            IsNew = false;
            EditingId = id;
            ReloadList();
            return null;
        }
        catch (DomainValidationException exception)
        {
            return exception.ToLocalizable();
        }
    }

    private void ReloadList()
    {
        using (var session = _database.OpenSession())
        {
            _allItems = [.. Sort(QueryItems(session))];
        }
        ApplyFilter();
    }

    private void ApplyFilter()
    {
        var search = SearchText?.Trim();
        var visible = _allItems.Where(item => ShowArchived || !item.IsArchived);
        var matches = string.IsNullOrEmpty(search)
            ? visible.ToList()
            : visible.Where(item => Contains(item.Title, search) || Contains(item.Subtitle, search)).ToList();

        _updatingSelection = true;
        try
        {
            Items.Clear();
            if (IsNew)
            {
                // always visible, also if it does not match the search
                Items.Add(MasterDataListItem.NewEntry);
            }
            foreach (var item in matches)
            {
                Items.Add(item);
            }
        }
        finally
        {
            _updatingSelection = false;
        }
        SetSelection(IsNew ? Items[0] : Items.FirstOrDefault(item => item.Id == EditingId));
        OnPropertyChanged(nameof(IsEditingArchived));
        OnPropertyChanged(nameof(ItemCountText));
        OnPropertyChanged(nameof(EmptyListHint));
        OnPropertyChanged(nameof(IsEmpty));
    }

    private static bool Contains(string? text, string search) =>
        text is not null && CultureInfo.CurrentCulture.CompareInfo.IndexOf(text, search, CompareOptions.IgnoreCase) >= 0;

    private void SetSelection(MasterDataListItem? item)
    {
        _updatingSelection = true;
        try
        {
            SelectedItem = item;
        }
        finally
        {
            _updatingSelection = false;
        }
    }
}
