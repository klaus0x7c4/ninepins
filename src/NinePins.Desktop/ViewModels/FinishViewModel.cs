using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.Logging;
using NHibernate.Linq;
using NinePins.Contracts;
using NinePins.Contracts.MatchReports;
using NinePins.Contracts.Validation;
using NinePins.Desktop.I18n;
using NinePins.Desktop.Infrastructure;
using NinePins.NHib;

namespace NinePins.Desktop.ViewModels;

/// <summary>
/// area "Finish" of the report page (ADR-0020): the checklist of the association with "referee OK" per team, the
/// team captains and the remarks. Every change is stored at once in a session of its own; a value the report
/// rejects stays at its field, marked, and is not stored. The check, finishing, reopening and deleting the report
/// are in FinishViewModel.Check.cs.
/// </summary>
public sealed partial class FinishViewModel : MatchReportAreaViewModel
{
    private readonly IDialogService _dialogs;
    private readonly TimeProvider _time;
    private readonly ILogger<FinishViewModel> _log;

    // set while a report is shown, so the change handlers do not store the shown values
    private bool _isShowing;
    // the stored team captains, so leaving an unchanged box does not store again
    private string? _storedHostCaptain;
    private string? _storedGuestCaptain;
    // the names of the registered players by team and league (LoadRegisteredNames)
    private readonly Dictionary<(Guid TeamId, Guid LeagueId), IReadOnlyList<string>> _registeredNames = [];

    public FinishViewModel(Database database, IDialogService dialogs, TimeProvider time, ILogger<FinishViewModel> log)
        : base(database)
    {
        ArgumentNullException.ThrowIfNull(dialogs);
        ArgumentNullException.ThrowIfNull(time);
        ArgumentNullException.ThrowIfNull(log);

        _dialogs = dialogs;
        _time = time;
        _log = log;
    }

    public static int MaxCaptainNameLength => MatchTeam.MaxCaptainNameLength;

    public static int MaxRemarksLength => MatchReport.MaxRemarksLength;

    public override MatchReportArea Area => MatchReportArea.Finish;

    /// <summary>
    /// false for a finished report: read-only
    /// </summary>
    [ObservableProperty]
    public partial bool IsEditable { get; private set; }

    /// <summary>
    /// e.g. "Checklist TKV"
    /// </summary>
    [ObservableProperty]
    public partial ILocalizable? ChecklistHeading { get; private set; }

    /// <summary>
    /// the items of the association, then "referee OK" of host and guest
    /// </summary>
    [ObservableProperty]
    public partial IReadOnlyList<ChecklistAnswerRow> Checklist { get; private set; } = [];

    /// <summary>
    /// e.g. "Host: KSV Musterstadt I"
    /// </summary>
    [ObservableProperty]
    public partial ILocalizable? HostCaptainLabel { get; private set; }

    /// <summary>
    /// free text (Q89); the typed text, stored by <see cref="StoreCaptainCommand"/>
    /// </summary>
    [ObservableProperty]
    public partial string? HostCaptain { get; set; }

    [ObservableProperty]
    public partial ILocalizable? HostCaptainError { get; private set; }

    /// <summary>
    /// suggestions while typing: the players of the line-up and of the team's registration (Q89)
    /// </summary>
    [ObservableProperty]
    public partial IReadOnlyList<string> HostCaptainSuggestions { get; private set; } = [];

    /// <inheritdoc cref="HostCaptainLabel"/>
    [ObservableProperty]
    public partial ILocalizable? GuestCaptainLabel { get; private set; }

    /// <inheritdoc cref="HostCaptain"/>
    [ObservableProperty]
    public partial string? GuestCaptain { get; set; }

    [ObservableProperty]
    public partial ILocalizable? GuestCaptainError { get; private set; }

    /// <inheritdoc cref="HostCaptainSuggestions"/>
    [ObservableProperty]
    public partial IReadOnlyList<string> GuestCaptainSuggestions { get; private set; } = [];

    /// <summary>
    /// printed on the report, e.g. substitutions (Q58, Q88) or incidents
    /// </summary>
    [ObservableProperty]
    public partial string? Remarks { get; set; }

    [ObservableProperty]
    public partial ILocalizable? RemarksError { get; private set; }

    public override bool HasPendingInput => PendingFields().Any();

    public override IReadOnlyList<ILocalizable> GetPendingInput()
    {
        return [.. PendingFields().Select(field => new LocalizedJoin(": ", [field.Label, field.Error]))];
    }

    public override void DiscardPendingInput()
    {
        HostCaptainError = null;
        GuestCaptainError = null;
        RemarksError = null;
        ShowStored();
    }

    public override void ForgetMasterData() => _registeredNames.Clear();

    /// <summary>
    /// shows checklist, team captains and remarks of <paramref name="report"/>; a field with input that is not
    /// stored keeps it
    /// </summary>
    public override void Show(MatchReport report)
    {
        ArgumentNullException.ThrowIfNull(report);

        _isShowing = true;
        try
        {
            ShowReport(report);
        }
        finally
        {
            _isShowing = false;
        }
    }

    /// <summary>
    /// stores the typed team captain (<see cref="HostCaptain"/>, <see cref="GuestCaptain"/>); called by the view when
    /// the focus leaves the box or a suggestion is chosen, not on every key, because the box hands over every
    /// character and moves the focus into its own suggestion list (Q89)
    /// </summary>
    [RelayCommand]
    private void StoreCaptain(MatchSide side)
    {
        var text = side == MatchSide.Host ? HostCaptain : GuestCaptain;
        Action<ILocalizable?> setError = side == MatchSide.Host ? error => HostCaptainError = error : error => GuestCaptainError = error;
        var stored = side == MatchSide.Host ? _storedHostCaptain : _storedGuestCaptain;
        var hasError = side == MatchSide.Host ? HostCaptainError is not null : GuestCaptainError is not null;
        if (!hasError && string.Equals(Normalize(text), stored, StringComparison.Ordinal))
        {
            return;
        }
        Store($"{side}Captain", report => report.GetTeam(side).CaptainName = text, setError);
    }

    partial void OnRemarksChanged(string? value) =>
        StoreUnlessShowing(nameof(Remarks), report => report.Remarks = value, error => RemarksError = error);

    /// <summary>
    /// answers "yes"; a second click removes the answer
    /// </summary>
    [RelayCommand]
    private void AnswerYes(ChecklistAnswerRow row) => Answer(row, true);

    /// <summary>
    /// answers "no"; a second click removes the answer
    /// </summary>
    [RelayCommand]
    private void AnswerNo(ChecklistAnswerRow row) => Answer(row, false);

    private void Answer(ChecklistAnswerRow row, bool answer)
    {
        ArgumentNullException.ThrowIfNull(row);

        bool? value = row.Answer == answer ? null : answer;
        Store("Checklist", report =>
        {
            if (row.Side is { } side)
            {
                report.GetTeam(side).RefereeOk = value;
            }
            else
            {
                report.ChecklistItems.Single(item => item.Number == row.ItemNumber).Answer = value;
            }
        }, _ => { });
    }

    private void ShowReport(MatchReport report)
    {
        ReportId = report.Id;
        IsEditable = report.State == MatchReportState.InProgress;
        ShowCheck(report);

        ChecklistHeading = new Localized("FinishView.Checklist", report.AssociationName);
        Checklist =
        [
            .. report.ChecklistItems.Select(item =>
                new ChecklistAnswerRow(item.Number, null, new NotLocalized(item.Text), item.Answer, IsEditable)
                {
                    AnswerYesCommand = AnswerYesCommand,
                    AnswerNoCommand = AnswerNoCommand,
                }),
            .. report.Teams.OrderBy(team => team.Side).Select(team => new ChecklistAnswerRow(
                null,
                team.Side,
                new Localized("FinishView.RefereeOk", new Localized($"MatchReportView.{team.Side}")),
                team.RefereeOk,
                IsEditable)
            {
                AnswerYesCommand = AnswerYesCommand,
                AnswerNoCommand = AnswerNoCommand,
            }),
        ];

        HostCaptainLabel = CaptainLabel(report.HostTeam);
        GuestCaptainLabel = CaptainLabel(report.GuestTeam);
        HostCaptainSuggestions = LoadSuggestions(report.HostTeam);
        GuestCaptainSuggestions = LoadSuggestions(report.GuestTeam);
        _storedHostCaptain = report.HostTeam.CaptainName;
        _storedGuestCaptain = report.GuestTeam.CaptainName;
        if (HostCaptainError is null)
        {
            HostCaptain = report.HostTeam.CaptainName;
        }
        if (GuestCaptainError is null)
        {
            GuestCaptain = report.GuestTeam.CaptainName;
        }
        if (RemarksError is null)
        {
            Remarks = report.Remarks;
        }
    }

    private static Localized CaptainLabel(MatchTeam team) =>
        new("FinishView.Captain", new Localized($"MatchReportView.{team.Side}"), team.TeamName);

    /// <summary>
    /// the names of the players lined up for <paramref name="team"/> and of the players with a playing right in
    /// the team's registration for the league, sorted
    /// </summary>
    private IReadOnlyList<string> LoadSuggestions(MatchTeam team)
    {
        var names = team.Positions
            .SelectMany(position => position.Players)
            .Select(player => player.FullName)
            .ToHashSet(StringComparer.CurrentCultureIgnoreCase);
        names.UnionWith(LoadRegisteredNames(team.Team.Id, team.Report.League.Id));

        var byName = StringComparer.Create(CultureInfo.CurrentCulture, ignoreCase: true);
        return [.. names.Order(byName)];
    }

    /// <summary>
    /// the names of the players with a playing right in the registration of the team for the league; loaded again
    /// only when team or league change
    /// </summary>
    private IReadOnlyList<string> LoadRegisteredNames(Guid teamId, Guid leagueId)
    {
        if (_registeredNames.TryGetValue((teamId, leagueId), out var cached))
        {
            return cached;
        }

        using var session = Database.OpenSession();
        var names = session.Query<TeamRegistration>()
            .Where(registration => registration.Team.Id == teamId && registration.League.Id == leagueId)
            .SelectMany(registration => registration.PlayingRights)
            .Select(right => new { right.Player.FirstName, right.Player.LastName })
            .ToList()
            .Select(player => $"{player.FirstName} {player.LastName}")
            .ToList();
        _registeredNames[(teamId, leagueId)] = names;
        return names;
    }

    /// <summary>
    /// trimmed, empty as null, as the report stores a name
    /// </summary>
    private static string? Normalize(string? text) => string.IsNullOrWhiteSpace(text) ? null : text.Trim();

    private void StoreUnlessShowing(string field, Action<MatchReport> change, Action<ILocalizable?> setError)
    {
        if (!_isShowing)
        {
            Store(field, change, setError);
        }
    }

    /// <summary>
    /// changes the stored report in a session of its own and shows it again; an error of the domain rules is
    /// shown at the field, the input stays and nothing is stored
    /// </summary>
    private void Store(string field, Action<MatchReport> change, Action<ILocalizable?> setError)
    {
        try
        {
            Change((_, report) => change(report), () =>
            {
                _log.LogInformation("{Field} of match report {Id} changed", field, ReportId);
                setError(null);
            });
        }
        catch (DomainValidationException exception)
        {
            _log.LogWarning("{Field} of match report {Id} not changed: {Error}", field, ReportId, exception.Error);
            setError(exception.ToLocalizable());
        }
    }

    private IEnumerable<(ILocalizable Label, ILocalizable Error)> PendingFields()
    {
        (ILocalizable? Label, ILocalizable? Error)[] fields =
        [
            (HostCaptainLabel, HostCaptainError),
            (GuestCaptainLabel, GuestCaptainError),
            (new Localized("FinishView.Remarks"), RemarksError),
        ];
        foreach (var (label, error) in fields)
        {
            if (error is not null)
            {
                yield return (label ?? new NotLocalized(string.Empty), error);
            }
        }
    }
}
