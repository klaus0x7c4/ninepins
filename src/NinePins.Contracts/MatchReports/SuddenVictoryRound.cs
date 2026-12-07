namespace NinePins.Contracts.MatchReports;

/// <summary>
/// one played round of the Sudden Victory of a cup match that ended in a draw (DKBC SpO C 3.5, Q116): only the pins
/// of each team are recorded; on equal pins the Sudden Victory is continued with another round and the pins are
/// added up; created by <see cref="MatchReport.AddSuddenVictoryRound"/>
/// </summary>
public class SuddenVictoryRound : Entity
{
    internal SuddenVictoryRound(MatchReport report, int number, int hostPins, int guestPins)
    {
        Report = report;
        Number = number;
        Change(hostPins, guestPins);
    }

    protected SuddenVictoryRound()
    {
        // always set by the internal constructor; this one is only used by NHibernate, which sets it
        Report = null!;
    }

    public virtual MatchReport Report { get; protected set; }

    /// <summary>
    /// 1 for the first round, 2 for the next one after equal pins, …
    /// </summary>
    public virtual int Number { get; protected set; }

    public virtual int HostPins { get; protected set; }

    public virtual int GuestPins { get; protected set; }

    /// <summary>
    /// the team with more pins in this round; null on equal pins (another round follows). As all earlier rounds
    /// are equal, the winner of the last round wins the Sudden Victory.
    /// </summary>
    public virtual MatchSide? Winner => WinnerOf(HostPins, GuestPins);

    /// <returns>the team with more pins; null on equal pins</returns>
    internal static MatchSide? WinnerOf(int hostPins, int guestPins) => hostPins > guestPins ? MatchSide.Host
        : guestPins > hostPins ? MatchSide.Guest
        : null;

    protected internal virtual void Change(int hostPins, int guestPins)
    {
        HostPins = hostPins;
        GuestPins = guestPins;
    }
}
