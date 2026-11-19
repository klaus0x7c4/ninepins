using CommunityToolkit.Mvvm.Input;
using NinePins.Contracts.MatchReports;
using NinePins.Desktop.I18n;

namespace NinePins.Desktop.ViewModels;

/// <summary>
/// line-up of one team in the area "Line-up" of the report page
/// </summary>
/// <param name="Heading">e.g. "Host: KSV Musterstadt I"</param>
/// <param name="Substitutions">e.g. "Substitutions 1 of 1"</param>
/// <param name="HasTooManySubstitutions">more substitutions than allowed (warning, Q58)</param>
public sealed record LineUpTeam(
    MatchSide Side,
    ILocalizable Heading,
    ILocalizable Substitutions,
    bool HasTooManySubstitutions,
    IReadOnlyList<LineUpPosition> Positions);

/// <summary>
/// a position of the line-up with its player and substitute; the commands change the stored report
/// </summary>
public sealed class LineUpPosition
{
    public LineUpPosition(
        MatchSide side,
        int number,
        LineUpPlayer? player,
        LineUpPlayer? substitute,
        bool isEditable,
        IAsyncRelayCommand<LineUpPosition> choosePlayer,
        IAsyncRelayCommand<LineUpPosition> chooseSubstitute,
        IAsyncRelayCommand<LineUpPosition> removePlayer,
        IAsyncRelayCommand<LineUpPosition> removeSubstitute)
    {
        Side = side;
        Number = number;
        Player = player;
        Substitute = substitute;
        IsEditable = isEditable;
        ChoosePlayerCommand = choosePlayer;
        ChooseSubstituteCommand = chooseSubstitute;
        RemovePlayerCommand = removePlayer;
        RemoveSubstituteCommand = removeSubstitute;
    }

    public MatchSide Side { get; }

    public int Number { get; }

    /// <summary>
    /// null if the position is empty (team playing short, Q57)
    /// </summary>
    public LineUpPlayer? Player { get; }

    public LineUpPlayer? Substitute { get; }

    public bool IsEmpty => Player is null;

    public bool HasPlayer => Player is not null;

    public bool HasSubstitute => Substitute is not null;

    /// <summary>
    /// false for a finished report
    /// </summary>
    public bool IsEditable { get; }

    public bool CanChoosePlayer => IsEditable && IsEmpty;

    public bool CanChangePlayer => IsEditable && HasPlayer;

    public bool CanAddSubstitute => IsEditable && HasPlayer && !HasSubstitute;

    public bool CanRemoveSubstitute => IsEditable && HasSubstitute;

    public IAsyncRelayCommand<LineUpPosition> ChoosePlayerCommand { get; }

    public IAsyncRelayCommand<LineUpPosition> ChooseSubstituteCommand { get; }

    public IAsyncRelayCommand<LineUpPosition> RemovePlayerCommand { get; }

    public IAsyncRelayCommand<LineUpPosition> RemoveSubstituteCommand { get; }
}

/// <summary>
/// player or substitute of a position as copied into the report (Q53)
/// </summary>
/// <param name="StandIn">"[E]" or "[OE]" for a stand-in from another team (Q31); null if none</param>
/// <param name="StandInHint">explanation of the marker; null if none</param>
/// <param name="Info">pass number, birth month and age group</param>
/// <param name="HasNoPlayingRight">warning: no playing right for the team in the league (Q59)</param>
public sealed record LineUpPlayer(
    string Name,
    string? StandIn,
    ILocalizable? StandInHint,
    ILocalizable Info,
    bool HasNoPlayingRight);
