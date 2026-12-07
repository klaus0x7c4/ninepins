using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using NinePins.Contracts.MatchReports;
using NinePins.Desktop.I18n;

namespace NinePins.Desktop.ViewModels;

/// <summary>
/// one round of the Sudden Victory in the card of the area "Results" (Q116, Q118): the pins of the host and the guest team as
/// typed. It is stored when both values are entered; incomplete or invalid input stays here and is marked, like
/// <see cref="ResultLaneRow"/>.
/// </summary>
public sealed partial class ResultSuddenVictoryRoundRow : ObservableObject
{
    private readonly Action<ResultSuddenVictoryRoundRow> _inputChanged;
    private bool _isShowing;

    /// <param name="inputChanged">called when the user changed a value</param>
    public ResultSuddenVictoryRoundRow(int number, Action<ResultSuddenVictoryRoundRow> inputChanged)
    {
        ArgumentNullException.ThrowIfNull(inputChanged);

        Number = number;
        Label = new Localized("ResultsView.SuddenVictoryRound", number);
        _inputChanged = inputChanged;
    }

    public int Number { get; }

    /// <summary>
    /// "Round 1"
    /// </summary>
    public ILocalizable Label { get; }

    [ObservableProperty]
    public partial string? HostPins { get; set; }

    [ObservableProperty]
    public partial string? GuestPins { get; set; }

    [ObservableProperty]
    public partial bool IsEditable { get; private set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsGuestOnlyInvalid))]
    public partial bool IsHostInvalid { get; private set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsGuestOnlyInvalid))]
    public partial bool IsGuestInvalid { get; private set; }

    /// <summary>
    /// only the guest value is invalid: its error is shown on the guest side, an error of both values on the host side
    /// </summary>
    public bool IsGuestOnlyInvalid => IsGuestInvalid && !IsHostInvalid;

    /// <summary>
    /// the stored round has a winner: the host or the guest pins are highlighted
    /// </summary>
    [ObservableProperty]
    public partial bool IsHostWinner { get; private set; }

    [ObservableProperty]
    public partial bool IsGuestWinner { get; private set; }

    /// <summary>
    /// why the input cannot be stored; null if it is stored or empty
    /// </summary>
    [ObservableProperty]
    public partial ILocalizable? Error { get; private set; }

    /// <summary>
    /// only one of the two values is entered
    /// </summary>
    public bool IsIncomplete { get; private set; }

    /// <summary>
    /// the stored pins; null for the row of the next round
    /// </summary>
    public (int Host, int Guest)? Stored { get; private set; }

    public bool HasPendingInput => Error is not null || IsIncomplete;

    /// <summary>
    /// shows the stored pins; input that is not stored is kept unless <paramref name="replaceInput"/>
    /// </summary>
    public void Show(SuddenVictoryRound? stored, bool isEditable, bool replaceInput)
    {
        Stored = stored is null ? null : (stored.HostPins, stored.GuestPins);
        IsEditable = isEditable;
        if (replaceInput || !HasPendingInput)
        {
            _isShowing = true;
            try
            {
                HostPins = stored?.HostPins.ToString(CultureInfo.CurrentCulture);
                GuestPins = stored?.GuestPins.ToString(CultureInfo.CurrentCulture);
            }
            finally
            {
                _isShowing = false;
            }
            SetError(null, null);
            IsIncomplete = false;
        }
        IsHostWinner = stored?.Winner == MatchSide.Host;
        IsGuestWinner = stored?.Winner == MatchSide.Guest;
    }

    /// <summary>
    /// checks the input and marks the field of an error
    /// </summary>
    /// <returns>the pins to store; null if both values are empty or the input is incomplete or invalid
    /// (<see cref="HasPendingInput"/>)</returns>
    public (int Host, int Guest)? Evaluate()
    {
        SetError(null, null);
        IsIncomplete = false;
        if (string.IsNullOrWhiteSpace(HostPins) && string.IsNullOrWhiteSpace(GuestPins))
        {
            return null;
        }
        var host = Parse(HostPins, MatchSide.Host);
        var guest = Parse(GuestPins, MatchSide.Guest);
        if (host is null || guest is null)
        {
            IsIncomplete = Error is null;
            return null;
        }
        return (host.Value, guest.Value);
    }

    /// <summary>
    /// marks an error found when the round was stored, e.g. by the domain; both values are marked
    /// </summary>
    public void ShowStoreError(ILocalizable error)
    {
        ArgumentNullException.ThrowIfNull(error);
        SetError(MatchSide.Host, error);
        IsGuestInvalid = true;
    }

    partial void OnHostPinsChanged(string? value) => OnInputChanged();

    partial void OnGuestPinsChanged(string? value) => OnInputChanged();

    private void OnInputChanged()
    {
        if (!_isShowing)
        {
            _inputChanged(this);
        }
    }

    /// <returns>the value; null if empty or invalid (the error is set)</returns>
    private int? Parse(string? text, MatchSide side)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return null;
        }
        if (!int.TryParse(text, NumberStyles.Integer, CultureInfo.CurrentCulture, out var value))
        {
            SetError(side, new Localized("ResultsView.NotANumber"));
            return null;
        }
        return value;
    }

    private void SetError(MatchSide? side, ILocalizable? error)
    {
        // keeps the first error if both values are invalid
        if (error is not null && Error is not null)
        {
            return;
        }
        Error = error;
        IsHostInvalid = side == MatchSide.Host;
        IsGuestInvalid = side == MatchSide.Guest;
    }
}
