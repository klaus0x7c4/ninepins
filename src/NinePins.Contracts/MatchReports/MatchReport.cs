using System.Collections.ObjectModel;
using System.Globalization;
using NinePins.Contracts.GameSystems;
using NinePins.Contracts.Validation;

namespace NinePins.Contracts.MatchReports;

/// <summary>
/// match report (*Spielbericht*) of a team match between a host and a guest team
/// (docs/requirements/domain-model.md, "Match")
/// </summary>
/// <remarks>
/// <para>Master data are referenced; the printed values (team, league, association, players) are
/// copied, so later changes of the master data do not alter the report (Q53). The venue data are
/// copied from the installation's venue and can be overridden (Q34).</para>
/// <para>The scoring is calculated from the lane results (<see cref="Score"/>); when the report is
/// finished, the result is stored in addition (Q52). A finished report cannot be changed until it is
/// reopened.</para>
/// </remarks>
public class MatchReport : Entity
{
    public const string DefaultCultureName = "de-DE";
    public const int MaxCultureNameLength = 20;
    public const int MaxMatchNumberLength = 20;
    public const int MaxLeagueNameLength = League.MaxNameLength;
    public const int MaxAssociationNameLength = Association.MaxNameLength;
    public const int MaxVenueNameLength = Venue.MaxNameLength;
    public const int MaxTownLength = Venue.MaxTownLength;
    public const int MaxPinMaterialLength = Venue.MaxPinMaterialLength;
    public const int MaxRefereeNameLength = 80;
    public const int MaxRemarksLength = 2000;

    private readonly IList<MatchTeam> _teams = new List<MatchTeam>();
    private readonly IList<MatchChecklistItem> _checklistItems = new List<MatchChecklistItem>();
    private readonly IList<SuddenVictoryRound> _suddenVictoryRounds = new List<SuddenVictoryRound>();
    // always set by the public constructor; the protected one is only used by NHibernate, which sets it
    private League _league = null!;
    private Association _association = null!;
    private string? _leagueName;
    private LeagueCategory? _leagueCategory;
    private string? _matchNumber;
    private int? _matchDay;
    private MatchKind _matchType;
    private DateOnly _date;
    private TimeOnly? _startTime;
    private TimeOnly? _endTime;
    private string? _venueName;
    private string? _town;
    private DateOnly? _laneCertificationValidUntil;
    private LaneClassification? _laneClassification;
    private LaneSurface? _laneSurface;
    private string? _pinMaterial;
    private int? _laneCount;
    private string? _refereeName;
    private string? _remarks;
    private bool _suddenVictory;

    /// <summary>
    /// creates a report in progress with empty line-ups; league name, category, association name and
    /// checklist are copied from the league (Q82), the match type is the league's default (Q86)
    /// </summary>
    /// <remarks><c>gameSystem</c>, <c>playersPerTeam</c>: usually the defaults of the league, but a match may
    /// be played differently, e.g. a friendly match with 4 players (Q54, Q82); <c>cultureName</c>: language of
    /// the printed report (Q41)</remarks>
    /// <exception cref="DomainValidationException"><see cref="ValidationError.PlayersPerTeamNotSupported"/>,
    /// <see cref="ValidationError.HostAndGuestTeamSame"/></exception>
    /// <exception cref="CultureNotFoundException"><paramref name="cultureName"/> is not a culture</exception>
    public MatchReport(League league, GameSystem gameSystem, int playersPerTeam, Team hostTeam, Team guestTeam, DateOnly date,
        string cultureName = DefaultCultureName)
    {
        ArgumentNullException.ThrowIfNull(league);
        ArgumentNullException.ThrowIfNull(hostTeam);
        ArgumentNullException.ThrowIfNull(guestTeam);
        var supported = GameSystemRules.For(Guard.Defined(gameSystem)).SupportedPlayersPerTeam;
        if (!supported.Contains(playersPerTeam))
        {
            throw new DomainValidationException(ValidationError.PlayersPerTeamNotSupported, playersPerTeam, string.Join(", ", supported));
        }
        if (hostTeam.Equals(guestTeam))
        {
            throw new DomainValidationException(ValidationError.HostAndGuestTeamSame);
        }

        // fields instead of the virtual properties, which must not be called by the constructor
        State = MatchReportState.InProgress;
        GameSystem = gameSystem;
        PlayersPerTeam = playersPerTeam;
        CultureName = CultureInfo.GetCultureInfo(cultureName).Name;
        _date = date;
        _matchType = league.MatchType;
        _teams.Add(new MatchTeam(this, MatchSide.Host, hostTeam, playersPerTeam));
        _teams.Add(new MatchTeam(this, MatchSide.Guest, guestTeam, playersPerTeam));
        _league = league;
        _leagueName = league.Name;
        _leagueCategory = league.Category;
        MaxSubstitutionsPerTeam = MaxSubstitutionsFor(league, playersPerTeam);
        _suddenVictory = league.SuddenVictory && GameSystemRules.For(gameSystem).HasSuddenVictory;
        CopyAssociationData(league.Association);
    }

    protected MatchReport()
    {
        // always set by the public constructor; this one is only used by NHibernate, which sets it
        CultureName = null!;
    }

    /// <summary>
    /// creates a report for a league match with the defaults of the league (game system, players per
    /// team) and the venue of the installation
    /// </summary>
    /// <inheritdoc cref="MatchReport(League, GameSystem, int, Team, Team, DateOnly, string)"/>
    public static MatchReport CreateLeagueMatch(League league, Team hostTeam, Team guestTeam, DateOnly date, Venue? venue,
        string cultureName = DefaultCultureName)
    {
        ArgumentNullException.ThrowIfNull(league);

        var report = new MatchReport(league, league.GameSystem, league.PlayersPerTeam, hostTeam, guestTeam, date, cultureName);
        if (venue is not null)
        {
            report.CopyVenue(venue);
        }
        return report;
    }

    public virtual MatchReportState State { get; protected set; }

    public virtual bool IsFinished => State == MatchReportState.Finished;

    /// <summary>
    /// the match was abandoned (Q94): read-only like a finished report, without a stored result
    /// </summary>
    public virtual bool IsAborted => State == MatchReportState.Aborted;

    /// <summary>
    /// the report can be changed: neither finished nor aborted
    /// </summary>
    public virtual bool IsInProgress => State == MatchReportState.InProgress;

    /// <summary>
    /// only a report in progress may be deleted, e.g. one created for testing (Q69); a finished report is reopened
    /// and corrected instead
    /// </summary>
    public virtual bool IsDeletable => State == MatchReportState.InProgress;

    /// <summary>
    /// how often the finished report was reopened (<see cref="Reopen"/>), e.g. to show that a report was
    /// corrected after it was finished
    /// </summary>
    public virtual int ReopenCount { get; protected set; }

    /// <summary>
    /// season whose age reference date decides the age groups of the players: the season of the league
    /// </summary>
    public virtual Season AgeGroupSeason => _league.Season;

    /// <summary>
    /// stored on the report, defaulted from the league, may differ from it (Q54, Q82); fixed when the report
    /// is created, as the line-up and the lane results depend on it
    /// </summary>
    public virtual GameSystem GameSystem { get; protected set; }

    public virtual int PlayersPerTeam { get; protected set; }

    public virtual GameSystemRules Rules => GameSystemRules.For(GameSystem);

    /// <summary>
    /// allowed substitutions per team (Q108): copied from the league's setting, or the default if the report has
    /// other players per team than its league (e.g. a friendly with 4 players); copied, so a later change of the
    /// league does not change the warnings of finished reports
    /// </summary>
    public virtual int MaxSubstitutionsPerTeam { get; protected set; }

    /// <summary>
    /// a draw is decided by a Sudden Victory (Q115): copied from the league when the report is created or the
    /// league is replaced, changeable for this report (not copied again by <see cref="RefreshMasterData"/>).
    /// Turning it off keeps the entered <see cref="SuddenVictoryRounds"/>; they are ignored and reported as a warning.
    /// </summary>
    /// <exception cref="DomainValidationException"><see cref="ValidationError.MatchReportFinished"/>,
    /// <see cref="ValidationError.SuddenVictoryNotSupported"/></exception>
    public virtual bool SuddenVictory
    {
        get => _suddenVictory;
        set => _suddenVictory = Change(() => value && !Rules.HasSuddenVictory
            ? throw new DomainValidationException(ValidationError.SuddenVictoryNotSupported)
            : value);
    }

    /// <summary>
    /// played rounds of the Sudden Victory, ordered by number (Q116)
    /// </summary>
    public virtual IReadOnlyList<SuddenVictoryRound> SuddenVictoryRounds => [.. _suddenVictoryRounds.OrderBy(s => s.Number)];

    /// <summary>
    /// result of the Sudden Victory: the pins of all its rounds added up, as a round on equal pins is continued
    /// (Q117); null if no round is entered
    /// </summary>
    public virtual (int Host, int Guest)? SuddenVictoryPins => _suddenVictoryRounds.Count == 0
        ? null
        : (_suddenVictoryRounds.Sum(r => r.HostPins), _suddenVictoryRounds.Sum(r => r.GuestPins));

    /// <summary>
    /// the most pins a team can score in one round of the Sudden Victory: 3 full throws of each player of the last
    /// round of the match
    /// (DKBC SpO C 3.5); a round has at most half as many players as the venue has lanes and the rounds are
    /// filled evenly (4 players on 6 lanes: 2 + 2, 6 players on 8 lanes: 3 + 3), the largest round counts if they
    /// cannot be; all players if the lanes are unknown
    /// </summary>
    public virtual int MaxSuddenVictoryRoundPins
    {
        get
        {
            var perRound = LaneCount is { } lanes ? Math.Clamp(lanes / 2, 1, PlayersPerTeam) : PlayersPerTeam;
            var rounds = (PlayersPerTeam + perRound - 1) / perRound;
            var players = (PlayersPerTeam + rounds - 1) / rounds;
            return players * GameSystemRules.SuddenVictoryThrowsPerPlayer * GameSystemRules.PinsPerThrow;
        }
    }

    /// <summary>
    /// language of the printed report, e.g. "de-DE" (Q41)
    /// </summary>
    public virtual string CultureName { get; protected set; }

    /// <summary>
    /// abbreviation or name of the league's association, printed in the header; copied when the report is
    /// created or the league is replaced by a league of another association
    /// </summary>
    public virtual string? AssociationName { get; protected set; }

    /// <summary>
    /// the association whose name and checklist were copied into the report; differs from the association of
    /// the league once that was changed in the master data, until <see cref="RefreshMasterData"/>
    /// </summary>
    public virtual Association Association => _association;

    /// <summary>
    /// every match has a league, cups and friendly matches as well (Q82); setting the league copies its name,
    /// category and <see cref="SuddenVictory"/> setting, and name and checklist of its association if that differs
    /// (answers of the old checklist are lost). Game system and players per team stay unchanged (Q54).
    /// </summary>
    /// <remarks>
    /// the age groups of the players are not determined again; call <see cref="RefreshMasterData"/>
    /// </remarks>
    /// <exception cref="DomainValidationException"><see cref="ValidationError.MatchReportFinished"/></exception>
    public virtual League League
    {
        get => _league;
        set
        {
            ArgumentNullException.ThrowIfNull(value);
            CheckInProgress();
            var associationChanged = !_association.Equals(value.Association);
            _league = value;
            _leagueName = value.Name;
            _leagueCategory = value.Category;
            MaxSubstitutionsPerTeam = MaxSubstitutionsFor(value, PlayersPerTeam);
            _suddenVictory = value.SuddenVictory && Rules.HasSuddenVictory;
            if (associationChanged)
            {
                CopyAssociationData(value.Association);
            }
        }
    }

    /// <summary>
    /// printed league name; copied from the league, can be changed for this report
    /// </summary>
    /// <exception cref="DomainValidationException"><see cref="ValidationError.NameTooLong"/>,
    /// <see cref="ValidationError.MatchReportFinished"/></exception>
    public virtual string? LeagueName
    {
        get => _leagueName;
        set => _leagueName = Change(() => Guard.OptionalText(value, MaxLeagueNameLength, ValidationError.NameTooLong));
    }

    /// <exception cref="DomainValidationException"><see cref="ValidationError.MatchReportFinished"/></exception>
    public virtual LeagueCategory? LeagueCategory
    {
        get => _leagueCategory;
        set => _leagueCategory = Change(() => Guard.Defined(value, nameof(LeagueCategory)));
    }

    /// <summary>
    /// official identifier of the match (*Spielnummer*)
    /// </summary>
    /// <exception cref="DomainValidationException"><see cref="ValidationError.MatchNumberTooLong"/>,
    /// <see cref="ValidationError.MatchReportFinished"/></exception>
    public virtual string? MatchNumber
    {
        get => _matchNumber;
        set => _matchNumber = Change(() => Guard.OptionalText(value, MaxMatchNumberLength, ValidationError.MatchNumberTooLong));
    }

    /// <exception cref="DomainValidationException"><see cref="ValidationError.MatchDayInvalid"/>,
    /// <see cref="ValidationError.MatchReportFinished"/></exception>
    public virtual int? MatchDay
    {
        get => _matchDay;
        set => _matchDay = Change(() => value < 1 ? throw new DomainValidationException(ValidationError.MatchDayInvalid) : value);
    }

    /// <exception cref="DomainValidationException"><see cref="ValidationError.MatchReportFinished"/></exception>
    public virtual MatchKind MatchType
    {
        get => _matchType;
        set => _matchType = Change(() => Guard.Defined(value, nameof(MatchType)));
    }

    /// <exception cref="DomainValidationException"><see cref="ValidationError.MatchReportFinished"/></exception>
    public virtual DateOnly Date
    {
        get => _date;
        set => _date = Change(() => value);
    }

    /// <summary>
    /// start of the match (*Spielbeginn*); required to finish the report
    /// </summary>
    /// <exception cref="DomainValidationException"><see cref="ValidationError.MatchReportFinished"/></exception>
    public virtual TimeOnly? StartTime
    {
        get => _startTime;
        set => _startTime = Change(() => value);
    }

    /// <summary>
    /// end of the match (*Spielende*); required to finish the report. An end time not after the start
    /// time means the match ended on the next day (e.g. 24-hour bowling, Q67), see <see cref="Duration"/>.
    /// </summary>
    /// <exception cref="DomainValidationException"><see cref="ValidationError.MatchReportFinished"/></exception>
    public virtual TimeOnly? EndTime
    {
        get => _endTime;
        set => _endTime = Change(() => value);
    }

    /// <summary>
    /// duration from <see cref="StartTime"/> to <see cref="EndTime"/>; an end time not after the start
    /// time is on the next day (equal times: 24 hours); null if a time is missing
    /// </summary>
    public virtual TimeSpan? Duration
    {
        get
        {
            if (StartTime is not { } start || EndTime is not { } end)
            {
                return null;
            }
            // TimeOnly subtraction runs on a circular clock: 01:00 - 23:00 = 2 hours
            var duration = end - start;
            return duration == TimeSpan.Zero ? TimeSpan.FromDays(1) : duration;
        }
    }

    /// <summary>
    /// the match ended on the next day (<see cref="EndTime"/> not after <see cref="StartTime"/>)
    /// </summary>
    public virtual bool EndsNextDay => StartTime is { } start && EndTime is { } end && end <= start;

    /// <exception cref="DomainValidationException"><see cref="ValidationError.NameTooLong"/>,
    /// <see cref="ValidationError.MatchReportFinished"/></exception>
    public virtual string? VenueName
    {
        get => _venueName;
        set => _venueName = Change(() => Guard.OptionalText(value, MaxVenueNameLength, ValidationError.NameTooLong));
    }

    /// <exception cref="DomainValidationException"><see cref="ValidationError.TownTooLong"/>,
    /// <see cref="ValidationError.MatchReportFinished"/></exception>
    public virtual string? Town
    {
        get => _town;
        set => _town = Change(() => Guard.OptionalText(value, MaxTownLength, ValidationError.TownTooLong));
    }

    /// <exception cref="DomainValidationException"><see cref="ValidationError.MatchReportFinished"/></exception>
    public virtual DateOnly? LaneCertificationValidUntil
    {
        get => _laneCertificationValidUntil;
        set => _laneCertificationValidUntil = Change(() => value);
    }

    /// <exception cref="DomainValidationException"><see cref="ValidationError.MatchReportFinished"/></exception>
    public virtual LaneClassification? LaneClassification
    {
        get => _laneClassification;
        set => _laneClassification = Change(() => Guard.Defined(value, nameof(LaneClassification)));
    }

    /// <exception cref="DomainValidationException"><see cref="ValidationError.MatchReportFinished"/></exception>
    public virtual LaneSurface? LaneSurface
    {
        get => _laneSurface;
        set => _laneSurface = Change(() => Guard.Defined(value, nameof(LaneSurface)));
    }

    /// <exception cref="DomainValidationException"><see cref="ValidationError.PinMaterialTooLong"/>,
    /// <see cref="ValidationError.MatchReportFinished"/></exception>
    public virtual string? PinMaterial
    {
        get => _pinMaterial;
        set => _pinMaterial = Change(() => Guard.OptionalText(value, MaxPinMaterialLength, ValidationError.PinMaterialTooLong));
    }

    /// <summary>
    /// number of lanes of the venue; used to estimate the duration of the match (Q66)
    /// </summary>
    /// <exception cref="DomainValidationException"><see cref="ValidationError.LaneCountInvalid"/>,
    /// <see cref="ValidationError.MatchReportFinished"/></exception>
    public virtual int? LaneCount
    {
        get => _laneCount;
        set => _laneCount = Change(() => Guard.LaneCount(value));
    }

    /// <summary>
    /// referee (free text, Q13)
    /// </summary>
    /// <exception cref="DomainValidationException"><see cref="ValidationError.RefereeNameTooLong"/>,
    /// <see cref="ValidationError.MatchReportFinished"/></exception>
    public virtual string? RefereeName
    {
        get => _refereeName;
        set => _refereeName = Change(() => Guard.OptionalText(value, MaxRefereeNameLength, ValidationError.RefereeNameTooLong));
    }

    /// <summary>
    /// free text, also for the substitutions ("B for A from throw 66", Q58)
    /// </summary>
    /// <exception cref="DomainValidationException"><see cref="ValidationError.RemarksTooLong"/>,
    /// <see cref="ValidationError.MatchReportFinished"/></exception>
    public virtual string? Remarks
    {
        get => _remarks;
        set => _remarks = Change(() => Guard.OptionalText(value, MaxRemarksLength, ValidationError.RemarksTooLong));
    }

    public virtual IReadOnlyList<MatchTeam> Teams => new ReadOnlyCollection<MatchTeam>(_teams);

    public virtual MatchTeam HostTeam => GetTeam(MatchSide.Host);

    public virtual MatchTeam GuestTeam => GetTeam(MatchSide.Guest);

    /// <summary>
    /// checklist copied from the association's template, ordered by number (Q60)
    /// </summary>
    public virtual IReadOnlyList<MatchChecklistItem> ChecklistItems => [.. _checklistItems.OrderBy(i => i.Number)];

    /// <summary>
    /// stored result (Q52): total pins of the host team; null while the report is in progress
    /// </summary>
    public virtual int? HostTotalPins { get; protected set; }

    /// <inheritdoc cref="HostTotalPins"/>
    public virtual int? GuestTotalPins { get; protected set; }

    /// <summary>
    /// stored result (Q52): set points of the host team, e.g. for the order of a league table; null while
    /// in progress or if the game system has no set points
    /// </summary>
    public virtual decimal? HostSetPoints { get; protected set; }

    /// <inheritdoc cref="HostSetPoints"/>
    public virtual decimal? GuestSetPoints { get; protected set; }

    /// <summary>
    /// stored result (Q52): final score of the host team; null while in progress or if the game
    /// system has no match points
    /// </summary>
    public virtual decimal? HostMatchPoints { get; protected set; }

    /// <inheritdoc cref="HostMatchPoints"/>
    public virtual decimal? GuestMatchPoints { get; protected set; }

    /// <summary>
    /// stored result (Q52): table points of the host team; null while the report is in progress
    /// </summary>
    public virtual int? HostTablePoints { get; protected set; }

    /// <inheritdoc cref="HostTablePoints"/>
    public virtual int? GuestTablePoints { get; protected set; }

    /// <summary>
    /// stored result (Q52, Q117): winner of a draw decided by Sudden Victory; null while in progress and for a match
    /// without Sudden Victory
    /// </summary>
    public virtual MatchSide? SuddenVictoryWinner { get; protected set; }

    public virtual MatchTeam GetTeam(MatchSide side)
    {
        return _teams.Single(t => t.Side == Guard.Defined(side));
    }

    /// <summary>
    /// copies the venue data as defaults; they can be overridden afterwards
    /// </summary>
    /// <exception cref="DomainValidationException"><see cref="ValidationError.MatchReportFinished"/></exception>
    public virtual void CopyVenue(Venue venue)
    {
        ArgumentNullException.ThrowIfNull(venue);
        CheckInProgress();

        VenueName = venue.Name;
        Town = venue.Town;
        LaneCertificationValidUntil = venue.LaneCertificationValidUntil;
        LaneClassification = venue.LaneClassification;
        LaneSurface = venue.LaneSurface;
        PinMaterial = venue.PinMaterial;
        LaneCount = venue.LaneCount;
    }

    /// <summary>
    /// the entry of <paramref name="player"/> in the line-up of either team (as player or substitute)
    /// </summary>
    /// <returns>null if the player is not in the line-up</returns>
    public virtual MatchPlayer? FindInLineUp(Player player)
    {
        ArgumentNullException.ThrowIfNull(player);
        return _teams
            .SelectMany(t => t.Positions)
            .SelectMany(p => p.Players)
            .FirstOrDefault(p => p.Player.Equals(player));
    }

    /// <summary>
    /// scoring of the current lane results; positions without a player count with 0 pins (Q57), a team
    /// without any player counts as not entered, so the report cannot be finished
    /// </summary>
    /// <remarks>
    /// a report with <see cref="SuddenVictory"/> has a winner and no table points (Q129); the winner of a draw is the team
    /// with more pins in all rounds of the Sudden Victory (<see cref="SuddenVictoryPins"/>, Q117)
    /// </remarks>
    public virtual MatchScore Score()
    {
        var score = Rules.Score(HostTeam.GetLaneResults(), GuestTeam.GetLaneResults());
        if (!SuddenVictory || !score.IsComplete)
        {
            return score;
        }
        score = score with { Host = score.Host with { TablePoints = null }, Guest = score.Guest with { TablePoints = null } };
        if (!Rules.IsSuddenVictoryDraw(score))
        {
            return score with
            {
                Winner = score.Host.MatchPoints != score.Guest.MatchPoints
                    ? new MatchWinner(score.Host.MatchPoints > score.Guest.MatchPoints ? MatchSide.Host : MatchSide.Guest, WinCriterion.MatchPoints)
                    : new MatchWinner(score.Host.SetPoints > score.Guest.SetPoints ? MatchSide.Host : MatchSide.Guest, WinCriterion.SetPoints),
            };
        }
        var winner = SuddenVictoryPins is { } pins ? SuddenVictoryRound.WinnerOf(pins.Host, pins.Guest) : null;
        return score with
        {
            IsSuddenVictoryDraw = true,
            SuddenVictoryWinner = winner,
            Winner = winner is { } side ? new MatchWinner(side, WinCriterion.SuddenVictory) : null,
        };
    }

    /// <summary>
    /// adds the next round of the Sudden Victory; a round on equal pins is continued by another one (Q116)
    /// </summary>
    /// <exception cref="DomainValidationException"><see cref="ValidationError.MatchReportFinished"/>,
    /// <see cref="ValidationError.SuddenVictoryNotPossible"/> (no Sudden Victory or no draw),
    /// <see cref="ValidationError.SuddenVictoryAlreadyDecided"/>,
    /// <see cref="ValidationError.SuddenVictoryPinsOutOfRange"/></exception>
    public virtual SuddenVictoryRound AddSuddenVictoryRound(int hostPins, int guestPins)
    {
        CheckInProgress();
        if (!Score().IsSuddenVictoryDraw)
        {
            throw new DomainValidationException(ValidationError.SuddenVictoryNotPossible);
        }
        var rounds = SuddenVictoryRounds;
        if (rounds.Count > 0 && rounds[^1].Winner is not null)
        {
            throw new DomainValidationException(ValidationError.SuddenVictoryAlreadyDecided);
        }
        CheckSuddenVictoryPins(hostPins, guestPins);

        var round = new SuddenVictoryRound(this, rounds.Count + 1, hostPins, guestPins);
        _suddenVictoryRounds.Add(round);
        return round;
    }

    /// <summary>
    /// corrects the pins of a round of the Sudden Victory; a round followed by another must stay equal
    /// </summary>
    /// <exception cref="ArgumentException"><paramref name="round"/> is not one of this report</exception>
    /// <exception cref="DomainValidationException"><see cref="ValidationError.MatchReportFinished"/>,
    /// <see cref="ValidationError.SuddenVictoryNotPossible"/> (no Sudden Victory or no draw any more; left-over
    /// rounds can only be removed), <see cref="ValidationError.SuddenVictoryPinsOutOfRange"/>,
    /// <see cref="ValidationError.SuddenVictoryMustBeEqual"/></exception>
    public virtual void ChangeSuddenVictoryRound(SuddenVictoryRound round, int hostPins, int guestPins)
    {
        ArgumentNullException.ThrowIfNull(round);
        CheckInProgress();
        if (!_suddenVictoryRounds.Contains(round))
        {
            throw new ArgumentException("The Sudden Victory round is not one of this match report", nameof(round));
        }
        if (!Score().IsSuddenVictoryDraw)
        {
            throw new DomainValidationException(ValidationError.SuddenVictoryNotPossible);
        }
        CheckSuddenVictoryPins(hostPins, guestPins);
        if (hostPins != guestPins && round.Number < _suddenVictoryRounds.Count)
        {
            throw new DomainValidationException(ValidationError.SuddenVictoryMustBeEqual);
        }
        round.Change(hostPins, guestPins);
    }

    /// <summary>
    /// removes the last round of the Sudden Victory, e.g. one entered by mistake; nothing happens if there is none
    /// </summary>
    /// <exception cref="DomainValidationException"><see cref="ValidationError.MatchReportFinished"/></exception>
    public virtual void RemoveLastSuddenVictoryRound()
    {
        CheckInProgress();
        var rounds = SuddenVictoryRounds;
        if (rounds.Count > 0)
        {
            _suddenVictoryRounds.Remove(rounds[^1]);
        }
    }

    /// <summary>
    /// removes all rounds of the Sudden Victory, e.g. those left from a draw that no longer exists
    /// (<see cref="WarningCode.SuddenVictoryNotNeeded"/>)
    /// </summary>
    /// <exception cref="DomainValidationException"><see cref="ValidationError.MatchReportFinished"/></exception>
    public virtual void RemoveSuddenVictoryRounds()
    {
        CheckInProgress();
        _suddenVictoryRounds.Clear();
    }

    /// <summary>
    /// entered lanes of the positions with a player, and the lanes these positions play in all
    /// </summary>
    public virtual (int Entered, int Total) LaneProgress()
    {
        var positions = Teams.SelectMany(team => team.Positions).Where(position => !position.IsEmpty).ToList();
        return (positions.Sum(position => position.Lanes.Count), positions.Count * Rules.LaneCount);
    }

    /// <summary>
    /// what is missing to finish the report (Q61): complete results, the winner of a Sudden Victory draw (Q118),
    /// start and end time, the names of both team captains
    /// </summary>
    /// <returns>empty if the report can be finished</returns>
    public virtual IReadOnlyList<ValidationError> GetFinishErrors()
    {
        return GetFinishErrors(Score());
    }

    /// <summary>
    /// finishes the report and stores the result (Q52)
    /// </summary>
    /// <exception cref="DomainValidationException"><see cref="ValidationError.MatchReportFinished"/>, the first
    /// of <see cref="GetFinishErrors()"/></exception>
    public virtual void Finish()
    {
        CheckInProgress();
        var score = Score();
        var errors = GetFinishErrors(score);
        if (errors.Count > 0)
        {
            throw new DomainValidationException(errors[0]);
        }

        HostTotalPins = score.Host.Totals.TotalPins;
        GuestTotalPins = score.Guest.Totals.TotalPins;
        HostSetPoints = score.Host.SetPoints;
        GuestSetPoints = score.Guest.SetPoints;
        HostMatchPoints = score.Host.MatchPoints;
        GuestMatchPoints = score.Guest.MatchPoints;
        HostTablePoints = score.Host.TablePoints;
        GuestTablePoints = score.Guest.TablePoints;
        SuddenVictoryWinner = score.SuddenVictoryWinner;
        State = MatchReportState.Finished;
    }

    /// <summary>
    /// records that the match was abandoned (Q94): the entered data are kept and may be incomplete, no result is
    /// stored; the report is read-only until it is reopened. How the match is scored is decided by the league
    /// manager or the sports regulations.
    /// </summary>
    /// <exception cref="DomainValidationException"><see cref="ValidationError.MatchReportFinished"/>,
    /// <see cref="ValidationError.MatchReportAborted"/></exception>
    public virtual void Abort()
    {
        CheckInProgress();
        State = MatchReportState.Aborted;
    }

    /// <summary>
    /// reopens a finished report, e.g. to correct a typo (Q14): the stored result is removed and stored again when
    /// the report is finished, <see cref="ReopenCount"/> is incremented. An aborted report is reopened e.g. when the
    /// match is continued; that is no correction, <see cref="ReopenCount"/> stays (Q94).
    /// </summary>
    /// <exception cref="InvalidOperationException">the report is in progress</exception>
    public virtual void Reopen()
    {
        if (IsInProgress)
        {
            throw new InvalidOperationException("Only a finished or aborted match report can be reopened");
        }
        if (IsFinished)
        {
            ReopenCount++;
        }
        State = MatchReportState.InProgress;
        HostTotalPins = null;
        GuestTotalPins = null;
        HostSetPoints = null;
        GuestSetPoints = null;
        HostMatchPoints = null;
        GuestMatchPoints = null;
        HostTablePoints = null;
        GuestTablePoints = null;
        SuddenVictoryWinner = null;
    }

    /// <summary>
    /// copies the master data again (Q53), e.g. after a typo in a player's name was corrected or the
    /// league or date was changed: association name, league name and category, team names, the data of all
    /// players and their age groups in <see cref="AgeGroupSeason"/>. The checklist is kept unless the league
    /// belongs to another association by now: then name and checklist of that association are copied, as
    /// when the league is replaced (answers of the old checklist are lost).
    /// </summary>
    /// <param name="ageGroups">all stored age groups</param>
    /// <exception cref="DomainValidationException"><see cref="ValidationError.MatchReportFinished"/>, the errors of
    /// <see cref="AgeGroupCalculator.FindAgeGroup(IEnumerable{AgeGroup}, Player, Season)"/></exception>
    public virtual void RefreshMasterData(IEnumerable<AgeGroup> ageGroups)
    {
        ArgumentNullException.ThrowIfNull(ageGroups);
        CheckInProgress();

        var association = _league.Association;
        if (association.Equals(_association))
        {
            AssociationName = association.Abbreviation ?? association.Name;
        }
        else
        {
            CopyAssociationData(association);
        }
        _leagueName = _league.Name;
        _leagueCategory = _league.Category;
        MaxSubstitutionsPerTeam = MaxSubstitutionsFor(_league, PlayersPerTeam);
        var groups = ageGroups as IReadOnlyCollection<AgeGroup> ?? [.. ageGroups];
        var season = AgeGroupSeason;
        foreach (var team in _teams)
        {
            team.RefreshMasterData(groups, season);
        }
    }

    private static int MaxSubstitutionsFor(League league, int playersPerTeam) => playersPerTeam == league.PlayersPerTeam
        ? league.MaxSubstitutionsPerTeam
        : League.DefaultMaxSubstitutionsPerTeam(playersPerTeam);

    /// <exception cref="DomainValidationException"><see cref="ValidationError.SuddenVictoryPinsOutOfRange"/></exception>
    private void CheckSuddenVictoryPins(int hostPins, int guestPins)
    {
        var max = MaxSuddenVictoryRoundPins;
        if (hostPins < 0 || guestPins < 0 || hostPins > max || guestPins > max)
        {
            throw new DomainValidationException(ValidationError.SuddenVictoryPinsOutOfRange, max);
        }
    }

    /// <exception cref="DomainValidationException"><see cref="ValidationError.MatchReportFinished"/></exception>
    protected virtual void CheckInProgress()
    {
        MatchReportGuard.InProgress(this);
    }

    private List<ValidationError> GetFinishErrors(MatchScore score)
    {
        var errors = new List<ValidationError>();
        if (!score.IsComplete)
        {
            errors.Add(ValidationError.ResultsIncomplete);
        }
        if (score is { IsSuddenVictoryDraw: true, SuddenVictoryWinner: null })
        {
            errors.Add(ValidationError.SuddenVictoryRequired);
        }
        if (StartTime is null)
        {
            errors.Add(ValidationError.StartTimeRequired);
        }
        if (EndTime is null)
        {
            errors.Add(ValidationError.EndTimeRequired);
        }
        if (_teams.Any(t => t.CaptainName is null))
        {
            errors.Add(ValidationError.CaptainNameRequired);
        }
        return errors;
    }

    /// <summary>
    /// checks the state before the new value is validated, so a finished report always reports
    /// <see cref="ValidationError.MatchReportFinished"/>
    /// </summary>
    private T Change<T>(Func<T> value)
    {
        CheckInProgress();
        return value();
    }

    private void CopyAssociationData(Association association)
    {
        _association = association;
        AssociationName = association.Abbreviation ?? association.Name;
        _checklistItems.Clear();
        foreach (var item in association.ChecklistItems)
        {
            _checklistItems.Add(new MatchChecklistItem(this, item.Number, item.Text));
        }
    }
}
