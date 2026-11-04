using NinePins.Contracts.Validation;

namespace NinePins.Contracts;

/// <summary>
/// item of the checklist template of an association (yes/no question on the match report, e.g.
/// "Protest"); copied into every new match report of a host team of the association (Q28, Q60).
/// Created by <see cref="Association.AddChecklistItem"/>.
/// </summary>
public class ChecklistTemplateItem : Entity
{
    public const int MaxTextLength = 120;

    private string _text = string.Empty;

    internal ChecklistTemplateItem(Association association, int number, string text)
    {
        Association = association;
        Number = number;
        Text = text;
    }

    protected ChecklistTemplateItem()
    {
        // always set by the internal constructor; this one is only used by NHibernate, which sets it
        Association = null!;
    }

    public virtual Association Association { get; protected set; }

    /// <summary>
    /// position in the checklist, starting at 1
    /// </summary>
    public virtual int Number { get; protected internal set; }

    /// <exception cref="DomainValidationException"><see cref="ValidationError.ChecklistItemTextRequired"/>,
    /// <see cref="ValidationError.ChecklistItemTextTooLong"/></exception>
    public virtual string Text
    {
        get => _text;
        set => _text = Guard.RequiredText(value, MaxTextLength, ValidationError.ChecklistItemTextRequired, ValidationError.ChecklistItemTextTooLong);
    }
}
