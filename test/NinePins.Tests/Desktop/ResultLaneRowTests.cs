using NinePins.Contracts;
using NinePins.Contracts.GameSystems;
using NinePins.Contracts.MatchReports;
using NinePins.Desktop.I18n;
using NinePins.Desktop.ViewModels;

namespace NinePins.Tests.Desktop;

public class ResultLaneRowTests
{
    private static readonly GameSystemRules Rules = GameSystemRules.For(GameSystem.Throws120);
    private readonly NoopLocalizer _localizer = new();
    private readonly List<ResultLaneRow> _changed = [];

    [Fact]
    public void Evaluate_CompleteAndValid_ResultToStore()
    {
        var row = Create("100", "150", "1");

        var input = row.Evaluate(Rules);

        Assert.Equal(new LaneResult(100, 150, 1), input.Result);
        Assert.False(input.IsPending);
        Assert.False(row.HasPendingInput);
    }

    [Fact]
    public void Evaluate_AllEmpty_Empty()
    {
        var row = Create(null, " ", "");

        var input = row.Evaluate(Rules);

        Assert.Same(LaneInput.Empty, input);
        Assert.False(row.HasPendingInput);
    }

    [Fact]
    public void Evaluate_OnlySomeValues_PendingIncompleteWithoutError()
    {
        var row = Create("100", "150", null);

        var input = row.Evaluate(Rules);

        Assert.True(input.IsPending);
        Assert.True(row.IsIncomplete);
        Assert.Null(row.Error);
        Assert.False(row.IsMissesInvalid);
    }

    [Fact]
    public void Evaluate_TotalLessThanFull_TotalPinsMarked()
    {
        var row = Create("100", "90", "0");

        Assert.True(row.Evaluate(Rules).IsPending);

        Assert.True(row.IsTotalPinsInvalid);
        Assert.False(row.IsFullPinsInvalid);
        Assert.Equal("ValidationError.TotalPinsLessThanFullPins", row.Error?.Get(_localizer));
    }

    [Theory]
    [InlineData("136", "150", "0", "ValidationError.FullPinsTooHigh", 0)]
    [InlineData("100", "300", "0", "ValidationError.ClearingPinsTooHigh", 1)]
    [InlineData("0", "0", "31", "ValidationError.MissesTooHigh", 2)]
    [InlineData("x", "150", "0", "ResultsView.NotANumber", 0)]
    [InlineData("100", "150", "-1", "ValidationError.LaneResultNegative", 2)]
    public void Evaluate_Invalid_FieldMarked(string full, string total, string misses, string error, int field)
    {
        var row = Create(full, total, misses);

        Assert.True(row.Evaluate(Rules).IsPending);

        Assert.Equal(error, row.Error?.Get(_localizer));
        Assert.Equal([field == 0, field == 1, field == 2], [row.IsFullPinsInvalid, row.IsTotalPinsInvalid, row.IsMissesInvalid]);
    }

    [Fact]
    public void Show_StoredResult_TextsAndCalculatedValuesWithoutInputEvent()
    {
        var row = Create(null, null, null);
        _changed.Clear();

        row.Show(new LaneResult(100, 150, 1), 1m, isEditable: true, [WarningCode.TotalPinsLow], replaceInput: false);

        Assert.Equal(("100", "150", "1", "50"), (row.FullPins, row.TotalPins, row.Misses, row.ClearingPins));
        Assert.True(row.IsSetWon);
        Assert.True(row.IsTotalPinsUnusual);
        Assert.Empty(_changed);
    }

    [Fact]
    public void Show_PendingInput_KeptUnlessReplaced()
    {
        var row = Create("100", null, null);
        row.Evaluate(Rules);

        row.Show(null, null, isEditable: true, [], replaceInput: false);
        Assert.Equal("100", row.FullPins);
        Assert.True(row.HasPendingInput);

        row.Show(null, null, isEditable: true, [], replaceInput: true);
        Assert.Null(row.FullPins);
        Assert.False(row.HasPendingInput);
    }

    [Fact]
    public void FullPins_ChangedByUser_ReportsInput()
    {
        var row = Create(null, null, null);
        _changed.Clear();

        row.FullPins = "99";

        Assert.Equal([row], _changed);
    }

    private ResultLaneRow Create(string? full, string? total, string? misses)
    {
        return new ResultLaneRow(MatchSide.Host, 1, 1, new NotLocalized("1. Satz"), _changed.Add)
        {
            FullPins = full,
            TotalPins = total,
            Misses = misses,
        };
    }
}
