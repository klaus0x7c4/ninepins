namespace NinePins.Contracts.MatchReports;

/// <summary>
/// yes/no item of the checklist of a match report, copied from the association's template when the
/// report is created (Q60)
/// </summary>
public class MatchChecklistItem : Entity
{
    public const int MaxTextLength = ChecklistTemplateItem.MaxTextLength;

    private bool? _answer;

    internal MatchChecklistItem(MatchReport report, int number, string text)
    {
        Report = report;
        Number = number;
        Text = text;
    }

    protected MatchChecklistItem()
    {
        // always set by the internal constructor; this one is only used by NHibernate, which sets them
        Report = null!;
        Text = null!;
    }

    public virtual MatchReport Report { get; protected set; }

    public virtual int Number { get; protected set; }

    public virtual string Text { get; protected set; }

    /// <summary>
    /// yes / no; null: not answered
    /// </summary>
    /// <exception cref="Validation.DomainValidationException"><see cref="Validation.ValidationError.MatchReportFinished"/></exception>
    public virtual bool? Answer
    {
        get => _answer;
        set
        {
            MatchReportGuard.InProgress(Report);
            _answer = value;
        }
    }
}
