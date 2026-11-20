namespace NinePins.Desktop.Infrastructure;

/// <summary>
/// the live score windows for a projector or a second monitor, one per match report (ADR-0022)
/// </summary>
public interface ILiveScoreWindows
{
    /// <summary>
    /// opens the live score window of the report; if it is open already, it is restored if minimized and brought
    /// to the front (Q102)
    /// </summary>
    void Show(Guid reportId);
}
