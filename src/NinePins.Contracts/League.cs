using NinePins.Contracts.GameSystems;
using NinePins.Contracts.MatchReports;
using NinePins.Contracts.Validation;

namespace NinePins.Contracts;

/// <summary>
/// league of a season, e.g. "3. Landesklasse Männer – 120 Wurf, Staffel II"; the division
/// (*Staffel*) is part of the name. Cups and friendly matches are leagues as well (e.g. "TKV-Pokal",
/// "Freundschaftsspiel"), so every match report has a league (Q82).
/// </summary>
public class League : Entity
{
    public const int MaxNameLength = 120;

    private string _name = string.Empty;
    private LeagueCategory _category;
    private int _maxSubstitutionsPerTeam;
    private bool _suddenVictory;
    private MatchKind _matchType = MatchKind.LeagueMatch;
    // always set by the public constructor; the protected one is only used by NHibernate, which sets it
    private Association _association = null!;

    /// <exception cref="DomainValidationException">see <see cref="Name"/>, <see cref="SetGameSystem"/></exception>
    public League(string name, Season season, Association association, LeagueCategory category, GameSystem gameSystem, int playersPerTeam)
    {
        ArgumentNullException.ThrowIfNull(season);

        Name = name;
        Season = season;
        Association = association;
        Category = category;
        SetGameSystem(gameSystem, playersPerTeam);
    }

    protected League()
    {
        // always set by the public constructor; this one is only used by NHibernate, which sets it
        Season = null!;
    }

    /// <exception cref="DomainValidationException"><see cref="ValidationError.NameRequired"/>,
    /// <see cref="ValidationError.NameTooLong"/></exception>
    public virtual string Name
    {
        get => _name;
        set => _name = Guard.RequiredText(value, MaxNameLength, ValidationError.NameRequired, ValidationError.NameTooLong);
    }

    /// <summary>
    /// a league belongs to one season; the team registrations of the season refer to it
    /// </summary>
    public virtual Season Season { get; protected set; }

    /// <summary>
    /// association running the league (e.g. DKBC for the 2. Bundesliga, TKV for a Landesklasse); the match
    /// reports of the league copy its name and checklist (Q60, Q82)
    /// </summary>
    public virtual Association Association
    {
        get => _association;
        set
        {
            ArgumentNullException.ThrowIfNull(value);
            _association = value;
        }
    }

    public virtual LeagueCategory Category
    {
        get => _category;
        set => _category = Guard.Defined(value, nameof(Category));
    }

    public virtual GameSystem GameSystem { get; protected set; }

    public virtual int PlayersPerTeam { get; protected set; }

    /// <summary>
    /// allowed substitutions per team, only used for the warning <see cref="WarningCode.TooManySubstitutions"/>
    /// (Q108); defaulted from the players per team (<see cref="DefaultMaxSubstitutionsPerTeam"/>), changeable
    /// for exceptions, e.g. youth with 4 players: 2
    /// </summary>
    /// <exception cref="DomainValidationException"><see cref="ValidationError.SubstitutionsOutOfRange"/></exception>
    public virtual int MaxSubstitutionsPerTeam
    {
        get => _maxSubstitutionsPerTeam;
        set
        {
            if (value < 0 || value > PlayersPerTeam)
            {
                throw new DomainValidationException(ValidationError.SubstitutionsOutOfRange, value, PlayersPerTeam);
            }
            _maxSubstitutionsPerTeam = value;
        }
    }

    /// <summary>
    /// every player of a club may play for its teams without a playing right of the registration, e.g. in a
    /// cup or a friendly match (Q82); players of other clubs still need a playing right
    /// </summary>
    public virtual bool AllClubPlayersEligible { get; set; }

    /// <summary>
    /// default match type of the league's reports, copied into a new report and changeable there (Q86), e.g. cup
    /// match for "TKV-Pokal", club match for "Freundschaftsspiel"; a league match unless set otherwise
    /// </summary>
    public virtual MatchKind MatchType
    {
        get => _matchType;
        set => _matchType = Guard.Defined(value, nameof(MatchType));
    }

    /// <summary>
    /// a draw is decided by a Sudden Victory, e.g. in a cup (*Sudden Victory on a draw*, Q115); copied into a new
    /// report and changeable there; only in a game system with Sudden Victory (120 throws), default off
    /// </summary>
    /// <exception cref="DomainValidationException"><see cref="ValidationError.SuddenVictoryNotSupported"/></exception>
    public virtual bool SuddenVictory
    {
        get => _suddenVictory;
        set => _suddenVictory = value && !GameSystemRules.For(GameSystem).HasSuddenVictory
            ? throw new DomainValidationException(ValidationError.SuddenVictoryNotSupported)
            : value;
    }

    /// <summary>
    /// sets the game system together with the number of players per team, as only certain
    /// combinations are allowed (e.g. 200 throws: always 6 players); another number of players resets
    /// <see cref="MaxSubstitutionsPerTeam"/> to its default, a game system without Sudden Victory turns off
    /// <see cref="SuddenVictory"/>
    /// </summary>
    /// <exception cref="DomainValidationException"><see cref="ValidationError.PlayersPerTeamNotSupported"/></exception>
    public virtual void SetGameSystem(GameSystem gameSystem, int playersPerTeam)
    {
        var rules = GameSystemRules.For(Guard.Defined(gameSystem));
        var supported = rules.SupportedPlayersPerTeam;
        if (!supported.Contains(playersPerTeam))
        {
            throw new DomainValidationException(ValidationError.PlayersPerTeamNotSupported, playersPerTeam, string.Join(", ", supported));
        }

        GameSystem = gameSystem;
        _suddenVictory &= rules.HasSuddenVictory;
        if (PlayersPerTeam != playersPerTeam)
        {
            PlayersPerTeam = playersPerTeam;
            MaxSubstitutionsPerTeam = DefaultMaxSubstitutionsPerTeam(playersPerTeam);
        }
    }

    /// <summary>
    /// 4 players → 1 substitution, 6 players → 2, in all game systems (DKBC SpO B 3.9, TKV Dfbst. 2.4.5.2)
    /// </summary>
    public static int DefaultMaxSubstitutionsPerTeam(int playersPerTeam) => playersPerTeam > 4 ? 2 : 1;
}
