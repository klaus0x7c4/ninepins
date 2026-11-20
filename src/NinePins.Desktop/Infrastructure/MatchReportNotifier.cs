namespace NinePins.Desktop.Infrastructure;

/// <summary>
/// tells other windows that a stored match report was changed or deleted, e.g. the live score windows
/// (ADR-0022); raised after the change is committed, on the UI thread
/// </summary>
/// <remarks>
/// the notification carries only the id: a receiver loads the report in a session of its own, the database stays
/// the single source of truth (ADR-0013)
/// </remarks>
public sealed class MatchReportNotifier
{
    /// <summary>
    /// a change of the report with this id is stored, including finishing, reopening and aborting
    /// </summary>
    public event EventHandler<Guid>? Changed;

    /// <summary>
    /// the report with this id is deleted
    /// </summary>
    public event EventHandler<Guid>? Deleted;

    /// <summary>
    /// a club is stored, e.g. with a new logo that the live score windows show
    /// </summary>
    public event EventHandler? ClubChanged;

    public void NotifyChanged(Guid reportId) => Changed?.Invoke(this, reportId);

    public void NotifyClubChanged() => ClubChanged?.Invoke(this, EventArgs.Empty);

    public void NotifyDeleted(Guid reportId) => Deleted?.Invoke(this, reportId);
}
