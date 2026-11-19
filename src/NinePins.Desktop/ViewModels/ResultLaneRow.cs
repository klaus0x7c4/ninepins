using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using NinePins.Contracts.GameSystems;
using NinePins.Contracts.MatchReports;
using NinePins.Contracts.Validation;
using NinePins.Desktop.I18n;

namespace NinePins.Desktop.ViewModels;

/// <summary>
/// one lane (set) of a player in the result entry (ADR-0020): full pins, total pins and misses as typed, the
/// calculated clearing pins and set points. A lane is stored when its three values are complete and valid; an
/// incomplete or invalid lane stays in the view model and is marked.
/// </summary>
public sealed partial class ResultLaneRow : ObservableObject
{
    private readonly Action<ResultLaneRow> _inputChanged;
    private bool _isShowing;

    /// <param name="inputChanged">called when the user changed a value (the view updates the values when the
    /// field is left)</param>
    public ResultLaneRow(MatchSide side, int position, int lane, ILocalizable label, Action<ResultLaneRow> inputChanged)
    {
        ArgumentNullException.ThrowIfNull(label);
        ArgumentNullException.ThrowIfNull(inputChanged);

        Side = side;
        Position = position;
        Lane = lane;
        Label = label;
        _inputChanged = inputChanged;
    }

    public MatchSide Side { get; }

    public int Position { get; }

    /// <summary>
    /// 1 to the lanes of the game system, in playing order (Q93)
    /// </summary>
    public int Lane { get; }

    /// <summary>
    /// "1. Satz" (120 throws) or "Bahn 1" (100/200 throws, Q93)
    /// </summary>
    public ILocalizable Label { get; }

    [ObservableProperty]
    public partial string? FullPins { get; set; }

    [ObservableProperty]
    public partial string? TotalPins { get; set; }

    [ObservableProperty]
    public partial string? Misses { get; set; }

    /// <summary>
    /// calculated from the stored result; empty while the lane is not stored
    /// </summary>
    [ObservableProperty]
    public partial string? ClearingPins { get; private set; }

    /// <summary>
    /// set points of the lane (120 throws) once both sides are entered
    /// </summary>
    [ObservableProperty]
    public partial ILocalizable? SetPoints { get; private set; }

    [ObservableProperty]
    public partial bool IsSetWon { get; private set; }

    [ObservableProperty]
    public partial bool IsEditable { get; private set; }

    // errors (red) and unusual values (yellow, Q65) per field

    [ObservableProperty]
    public partial bool IsFullPinsInvalid { get; private set; }

    [ObservableProperty]
    public partial bool IsTotalPinsInvalid { get; private set; }

    [ObservableProperty]
    public partial bool IsMissesInvalid { get; private set; }

    [ObservableProperty]
    public partial bool IsFullPinsUnusual { get; private set; }

    [ObservableProperty]
    public partial bool IsTotalPinsUnusual { get; private set; }

    [ObservableProperty]
    public partial bool IsMissesUnusual { get; private set; }

    [ObservableProperty]
    public partial bool IsClearingPinsUnusual { get; private set; }

    /// <summary>
    /// why the input cannot be stored; null if it is stored or empty
    /// </summary>
    public ILocalizable? Error { get; private set; }

    /// <summary>
    /// some, but not all three values are entered
    /// </summary>
    public bool IsIncomplete { get; private set; }

    /// <summary>
    /// the stored result; null if none is stored
    /// </summary>
    public LaneResult? Stored { get; private set; }

    /// <summary>
    /// input that is not stored: incomplete or invalid
    /// </summary>
    public bool HasPendingInput => Error is not null || IsIncomplete;

    /// <summary>
    /// shows the stored result and the calculated values; input that is not stored is kept unless
    /// <paramref name="replaceInput"/>
    /// </summary>
    public void Show(LaneResult? stored, decimal? setPoints, bool isEditable, IReadOnlyCollection<WarningCode> warnings, bool replaceInput)
    {
        ArgumentNullException.ThrowIfNull(warnings);

        Stored = stored;
        IsEditable = isEditable;
        if (replaceInput || !HasPendingInput)
        {
            _isShowing = true;
            try
            {
                FullPins = stored?.FullPins.ToString(CultureInfo.CurrentCulture);
                TotalPins = stored?.TotalPins.ToString(CultureInfo.CurrentCulture);
                Misses = stored?.Misses.ToString(CultureInfo.CurrentCulture);
            }
            finally
            {
                _isShowing = false;
            }
            SetError(null, null);
            IsIncomplete = false;
        }
        ClearingPins = stored?.ClearingPins.ToString(CultureInfo.CurrentCulture);
        SetPoints = setPoints is { } points ? new Localized("MatchReportView.PointsValue", points) : null;
        IsSetWon = setPoints == 1;
        IsFullPinsUnusual = warnings.Contains(WarningCode.FullPinsHigh);
        IsTotalPinsUnusual = warnings.Contains(WarningCode.TotalPinsLow) || warnings.Contains(WarningCode.TotalPinsHigh);
        IsMissesUnusual = warnings.Contains(WarningCode.MissesHigh);
        IsClearingPinsUnusual = warnings.Contains(WarningCode.ClearingPinsHigh);
    }

    /// <summary>
    /// checks the input with the rules of the domain (<see cref="LaneResult"/>,
    /// <see cref="GameSystemRules.CheckLaneResult"/>) and marks the field of an error
    /// </summary>
    /// <returns>the result to store, <see cref="LaneInput.Empty"/> if all three values are empty, or
    /// <see cref="LaneInput.Pending"/> if the input is incomplete or invalid</returns>
    public LaneInput Evaluate(GameSystemRules rules)
    {
        ArgumentNullException.ThrowIfNull(rules);

        SetError(null, null);
        IsIncomplete = false;
        var texts = new[] { FullPins, TotalPins, Misses };
        if (texts.All(string.IsNullOrWhiteSpace))
        {
            return LaneInput.Empty;
        }

        var values = new int[3];
        var isIncomplete = false;
        for (var field = 0; field < 3; field++)
        {
            if (string.IsNullOrWhiteSpace(texts[field]))
            {
                isIncomplete = true;
                continue;
            }
            if (!int.TryParse(texts[field], NumberStyles.Integer, CultureInfo.CurrentCulture, out var value))
            {
                SetError((LaneField)field, new Localized("ResultsView.NotANumber"));
                return LaneInput.Pending;
            }
            if (value < 0)
            {
                SetError((LaneField)field, ValidationError.LaneResultNegative.ToLocalizable());
                return LaneInput.Pending;
            }
            values[field] = value;
        }
        if (isIncomplete)
        {
            IsIncomplete = true;
            return LaneInput.Pending;
        }

        try
        {
            var result = new LaneResult(values[0], values[1], values[2]);
            rules.CheckLaneResult(result);
            return new LaneInput(result);
        }
        catch (DomainValidationException exception)
        {
            SetError(FieldOf(exception.Error), exception.ToLocalizable());
            return LaneInput.Pending;
        }
    }

    /// <summary>
    /// marks an error the domain found when the result was stored
    /// </summary>
    public void ShowStoreError(DomainValidationException exception)
    {
        ArgumentNullException.ThrowIfNull(exception);
        SetError(FieldOf(exception.Error), exception.ToLocalizable());
    }

    partial void OnFullPinsChanged(string? value) => OnInputChanged();

    partial void OnTotalPinsChanged(string? value) => OnInputChanged();

    partial void OnMissesChanged(string? value) => OnInputChanged();

    private void OnInputChanged()
    {
        if (!_isShowing)
        {
            _inputChanged(this);
        }
    }

    private static LaneField FieldOf(ValidationError error) => error switch
    {
        ValidationError.FullPinsTooHigh => LaneField.FullPins,
        ValidationError.MissesTooHigh => LaneField.Misses,
        // total < full, too many clearing pins: the total pins are the value to check
        _ => LaneField.TotalPins,
    };

    private void SetError(LaneField? field, ILocalizable? error)
    {
        Error = error;
        IsFullPinsInvalid = field == LaneField.FullPins;
        IsTotalPinsInvalid = field == LaneField.TotalPins;
        IsMissesInvalid = field == LaneField.Misses;
    }

    private enum LaneField
    {
        FullPins = 0,
        TotalPins = 1,
        Misses = 2,
    }
}

/// <summary>
/// outcome of checking the input of a lane: a result to store, empty, or pending (incomplete or invalid)
/// </summary>
public sealed class LaneInput
{
    private LaneInput(LaneResult? result, bool isPending)
    {
        Result = result;
        IsPending = isPending;
    }

    public LaneInput(LaneResult result)
        : this(result ?? throw new ArgumentNullException(nameof(result)), false)
    {
    }

    /// <summary>
    /// all three values are empty: a stored result is removed
    /// </summary>
    public static LaneInput Empty { get; } = new(null, false);

    /// <summary>
    /// incomplete or invalid: nothing is stored
    /// </summary>
    public static LaneInput Pending { get; } = new(null, true);

    /// <summary>
    /// the result to store; null if empty or pending
    /// </summary>
    public LaneResult? Result { get; }

    public bool IsPending { get; }
}
