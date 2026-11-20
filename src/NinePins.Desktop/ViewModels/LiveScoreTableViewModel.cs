namespace NinePins.Desktop.ViewModels;

/// <summary>
/// the players of the live score window: one row per position with host and guest mirrored (ADR-0022); one view
/// per kind of game system
/// </summary>
public abstract class LiveScoreTableViewModel : ViewModelBase
{
    private protected LiveScoreTableViewModel(IReadOnlyList<LiveScoreRow> rows)
    {
        ArgumentNullException.ThrowIfNull(rows);
        Rows = rows;
    }

    /// <summary>
    /// one row per position, in line-up order; only as many as players per team (Q95)
    /// </summary>
    public IReadOnlyList<LiveScoreRow> Rows { get; }
}

/// <summary>
/// 120 throws: name · throws · misses · set 1–4 · SP · MP · pins
/// </summary>
public sealed class LiveScore120TableViewModel(IReadOnlyList<LiveScoreRow> rows) : LiveScoreTableViewModel(rows);

/// <summary>
/// 100/200 throws: name with lane dots · throws · full · clearing · misses · total (Q98)
/// </summary>
public sealed class LiveScoreTotalPinsTableViewModel(IReadOnlyList<LiveScoreRow> rows) : LiveScoreTableViewModel(rows);
