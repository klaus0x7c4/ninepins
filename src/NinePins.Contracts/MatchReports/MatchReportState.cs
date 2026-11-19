namespace NinePins.Contracts.MatchReports;

/// <summary>
/// lifecycle of a match report; the value is stored, so values are never renumbered
/// </summary>
public enum MatchReportState
{
    InProgress = 1,
    /// <summary>finished; can be reopened (Q14)</summary>
    Finished = 2,
    /// <summary>the match was abandoned (Q94); the entered data are kept, may be incomplete, no result is stored;
    /// can be reopened, e.g. when the match is continued</summary>
    Aborted = 3,
}
