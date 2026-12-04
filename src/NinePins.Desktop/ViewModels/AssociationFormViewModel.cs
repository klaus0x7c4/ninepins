using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using NinePins.Contracts;
using NinePins.Desktop.I18n;

namespace NinePins.Desktop.ViewModels;

/// <summary>
/// form of an association with its checklist for the match reports (Q60); the input is checked by the
/// rules of <see cref="Association"/> itself (ADR-0011)
/// </summary>
public sealed partial class AssociationFormViewModel : ViewModelBase, IMasterDataForm
{
    private static readonly ILocalizable NewTitle = new Localized("AssociationForm.New");
    private static readonly ILocalizable NewSubtitle = new Localized("MasterDataView.NewEntryHint");

    private FormValues? _loaded;

    /// <summary>
    /// the ids of the checklist items added by <see cref="ApplyTo"/>; given to their rows by
    /// <see cref="AcceptChanges"/>, as they only exist once the transaction is committed
    /// </summary>
    private readonly List<(ChecklistItemRow Row, Guid Id)> _addedItems = [];

    public AssociationFormViewModel()
    {
        Checklist.CollectionChanged += (_, _) => Renumber();
    }

    public static int MaxNameLength => Association.MaxNameLength;

    public static int MaxAbbreviationLength => Association.MaxAbbreviationLength;

    public static int MaxChecklistItemLength => ChecklistTemplateItem.MaxTextLength;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Heading))]
    public partial string? Name { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(SubHeading))]
    public partial string? Abbreviation { get; set; }

    /// <summary>
    /// stand-ins are marked [E] / [OE] (Q112)
    /// </summary>
    [ObservableProperty]
    public partial bool MarkStandIns { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Heading), nameof(SubHeading))]
    public partial bool IsNew { get; private set; }

    [ObservableProperty]
    public partial ILocalizable? NameError { get; private set; }

    [ObservableProperty]
    public partial ILocalizable? AbbreviationError { get; private set; }

    /// <summary>
    /// the yes/no questions of the match report, in this order
    /// </summary>
    public ObservableCollection<ChecklistItemRow> Checklist { get; } = [];

    /// <summary>
    /// header of the form: the name, "New association" while none is entered
    /// </summary>
    public ILocalizable Heading => string.IsNullOrWhiteSpace(Name) ? NewTitle : new NotLocalized(Name.Trim());

    /// <summary>
    /// below the header: the abbreviation, or the hint that a new entry is saved when it is left
    /// </summary>
    public ILocalizable? SubHeading => IsNew
        ? NewSubtitle
        : string.IsNullOrWhiteSpace(Abbreviation) ? null : new NotLocalized(Abbreviation.Trim());

    public bool HasChanges => CurrentValues() != _loaded;

    /// <summary>
    /// shows <paramref name="association"/>; null: a new association with the default checklist (Q81),
    /// which counts as unchanged until something is entered (an untouched new entry is not saved)
    /// </summary>
    public void Load(Association? association)
    {
        Name = association?.Name;
        Abbreviation = association?.Abbreviation;
        MarkStandIns = association?.MarkStandIns ?? false;
        Checklist.Clear();
        _addedItems.Clear();
        var items = association is null
            ? DefaultChecklist.ItemTexts.Select(text => new ChecklistItemRow(null, text))
            : association.ChecklistItems.Select(item => new ChecklistItemRow(item.Id, item.Text));
        foreach (var row in items)
        {
            Checklist.Add(row);
        }
        IsNew = association is null;
        NameError = null;
        AbbreviationError = null;
        _loaded = CurrentValues();
    }

    /// <summary>
    /// checks the input with the rules of <see cref="Association"/> and shows the errors at the fields
    /// </summary>
    /// <returns>the errors in the order of the fields; empty if the input is valid</returns>
    public IReadOnlyList<ILocalizable> Validate()
    {
        // an association only for checking the input; its constructor value is a valid placeholder
        var probe = new Association("-");
        NameError = ValidationTexts.Check(() => probe.Name = Name!);
        AbbreviationError = ValidationTexts.Check(() => probe.Abbreviation = Abbreviation);
        foreach (var row in Checklist)
        {
            row.TextError = ValidationTexts.Check(() => probe.AddChecklistItem(row.Text!));
        }

        return new[] { NameError, AbbreviationError }
            .Concat(Checklist.Select(row => row.TextError))
            .OfType<ILocalizable>()
            .ToList();
    }

    /// <summary>
    /// a new association with the input; <see cref="Validate"/> must have succeeded
    /// </summary>
    public Association CreateAssociation()
    {
        var association = new Association(Name!, Abbreviation);
        ApplyTo(association);
        return association;
    }

    /// <summary>
    /// copies the input into <paramref name="association"/>: name, abbreviation, stand-in marker and the checklist with
    /// added, changed, removed and moved items; <see cref="Validate"/> must have succeeded
    /// </summary>
    public void ApplyTo(Association association)
    {
        ArgumentNullException.ThrowIfNull(association);

        association.Name = Name!;
        association.Abbreviation = Abbreviation;
        association.MarkStandIns = MarkStandIns;

        var rowIds = Checklist.Select(row => row.Id).OfType<Guid>().ToHashSet();
        foreach (var removed in association.ChecklistItems.Where(item => !rowIds.Contains(item.Id)).ToList())
        {
            association.RemoveChecklistItem(removed);
        }

        var items = association.ChecklistItems.ToDictionary(item => item.Id);
        _addedItems.Clear();
        var number = 1;
        foreach (var row in Checklist)
        {
            if (row.Id is { } id && items.TryGetValue(id, out var item))
            {
                item.Text = row.Text!;
            }
            else
            {
                item = association.AddChecklistItem(row.Text!);
                _addedItems.Add((row, item.Id));
            }
            association.MoveChecklistItem(item, number++);
        }
    }

    /// <summary>
    /// marks the current input as saved; the added checklist items get the ids of the stored items
    /// </summary>
    public void AcceptChanges()
    {
        foreach (var (row, id) in _addedItems)
        {
            row.Id = id;
        }
        _addedItems.Clear();
        IsNew = false;
        _loaded = CurrentValues();
    }

    partial void OnNameChanged(string? value) => NameError = null;

    partial void OnAbbreviationChanged(string? value) => AbbreviationError = null;

    [RelayCommand]
    private void AddChecklistItem() => Checklist.Add(new ChecklistItemRow(null, null));

    [RelayCommand]
    private void RemoveChecklistItem(ChecklistItemRow row) => Checklist.Remove(row);

    [RelayCommand]
    private void MoveChecklistItemUp(ChecklistItemRow row)
    {
        var index = Checklist.IndexOf(row);
        if (index > 0)
        {
            Checklist.Move(index, index - 1);
        }
    }

    [RelayCommand]
    private void MoveChecklistItemDown(ChecklistItemRow row)
    {
        var index = Checklist.IndexOf(row);
        if (index >= 0 && index < Checklist.Count - 1)
        {
            Checklist.Move(index, index + 1);
        }
    }

    private void Renumber()
    {
        for (var i = 0; i < Checklist.Count; i++)
        {
            Checklist[i].Number = i + 1;
        }
    }

    /// <summary>
    /// texts are compared trimmed and with empty as null, as the entity stores them
    /// </summary>
    private FormValues CurrentValues() => new(
        Normalize(Name),
        Normalize(Abbreviation),
        MarkStandIns,
        string.Join("\n", Checklist.Select(row => $"{row.Id}|{Normalize(row.Text)}")));

    private static string? Normalize(string? text) => string.IsNullOrWhiteSpace(text) ? null : text.Trim();

    /// <param name="Checklist">id and text of every item in order</param>
    private sealed record FormValues(string? Name, string? Abbreviation, bool MarkStandIns, string Checklist);
}
