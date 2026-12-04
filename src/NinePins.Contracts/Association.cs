using NinePins.Contracts.Validation;

namespace NinePins.Contracts;

/// <summary>
/// (state) association a club belongs to, e.g. TKV (Thüringer Kegelverband)
/// </summary>
public class Association : Entity
{
    public const int MaxNameLength = 80;
    public const int MaxAbbreviationLength = 10;

    private string _name = string.Empty;
    private string? _abbreviation;
    private readonly IList<ChecklistTemplateItem> _checklistItems = new List<ChecklistTemplateItem>();

    /// <exception cref="DomainValidationException">see <see cref="Name"/>, <see cref="Abbreviation"/></exception>
    public Association(string name, string? abbreviation = null)
    {
        Name = name;
        Abbreviation = abbreviation;
    }

    protected Association()
    {
    }

    /// <summary>
    /// full name, e.g. "Thüringer Kegelverband"
    /// </summary>
    /// <exception cref="DomainValidationException"><see cref="ValidationError.NameRequired"/>,
    /// <see cref="ValidationError.NameTooLong"/></exception>
    public virtual string Name
    {
        get => _name;
        set => _name = Guard.RequiredText(value, MaxNameLength, ValidationError.NameRequired, ValidationError.NameTooLong);
    }

    /// <summary>
    /// optional short name used in the report header, e.g. "TKV"
    /// </summary>
    /// <exception cref="DomainValidationException"><see cref="ValidationError.AbbreviationTooLong"/></exception>
    public virtual string? Abbreviation
    {
        get => _abbreviation;
        set => _abbreviation = Guard.OptionalText(value, MaxAbbreviationLength, ValidationError.AbbreviationTooLong);
    }

    /// <summary>
    /// stand-ins from other teams of the club are marked [E] / [OE] on the reports (Q31, Q112); off by default,
    /// the TKV no longer requires the marker
    /// </summary>
    public virtual bool MarkStandIns { get; set; }

    /// <summary>
    /// checklist template for the match reports, ordered by <see cref="ChecklistTemplateItem.Number"/>
    /// (Q60); a new association is filled with the default items by the UI (texts in the language
    /// of the reports)
    /// </summary>
    public virtual IReadOnlyList<ChecklistTemplateItem> ChecklistItems => [.. _checklistItems.OrderBy(i => i.Number)];

    /// <summary>
    /// appends an item to the checklist template
    /// </summary>
    /// <exception cref="DomainValidationException">see <see cref="ChecklistTemplateItem.Text"/></exception>
    public virtual ChecklistTemplateItem AddChecklistItem(string text)
    {
        var item = new ChecklistTemplateItem(this, _checklistItems.Count + 1, text);
        _checklistItems.Add(item);
        return item;
    }

    /// <summary>
    /// removes an item; the following items move up
    /// </summary>
    /// <returns>false if the item does not belong to this association</returns>
    public virtual bool RemoveChecklistItem(ChecklistTemplateItem item)
    {
        ArgumentNullException.ThrowIfNull(item);
        if (!_checklistItems.Remove(item))
        {
            return false;
        }
        Renumber();
        return true;
    }

    /// <summary>
    /// moves an item to another position (1 = first)
    /// </summary>
    /// <exception cref="ArgumentException">the item does not belong to this association</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="number"/> outside the checklist</exception>
    public virtual void MoveChecklistItem(ChecklistTemplateItem item, int number)
    {
        ArgumentNullException.ThrowIfNull(item);
        ArgumentOutOfRangeException.ThrowIfLessThan(number, 1);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(number, _checklistItems.Count);
        var items = ChecklistItems.ToList();
        if (!items.Remove(item))
        {
            throw new ArgumentException("The checklist item does not belong to this association", nameof(item));
        }
        items.Insert(number - 1, item);
        for (var i = 0; i < items.Count; i++)
        {
            items[i].Number = i + 1;
        }
    }

    private void Renumber()
    {
        var number = 1;
        foreach (var item in _checklistItems.OrderBy(i => i.Number))
        {
            item.Number = number++;
        }
    }
}
