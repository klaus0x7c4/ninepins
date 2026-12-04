using NinePins.Contracts.MatchReports;

namespace NinePins.Desktop.ViewModels;

/// <summary>
/// result of the player selection
/// </summary>
/// <param name="StandIn">chosen as a stand-in from another team of the club (Q31); null: player of the team</param>
/// <param name="FromThrow">substitute only: first throw of the substitute; null if not entered</param>
/// <param name="AppendRemark">substitute only: append "B für A ab Wurf N." (Q88) or "B für A in der Einspielzeit."
/// (Q109) to the remarks; only with <paramref name="FromThrow"/> or <paramref name="InWarmUp"/></param>
/// <param name="InWarmUp">substitute only: substituted during the warm-up (Q109); <paramref name="FromThrow"/> is null</param>
public sealed record PlayerSelection(Guid PlayerId, StandInMarker? StandIn, int? FromThrow, bool AppendRemark, bool InWarmUp = false);
