using NinePins.Contracts.MatchReports;
using NinePins.Desktop.I18n;
using NinePins.Desktop.ViewModels;

namespace NinePins.Tests.Desktop;

public class PlayerSelectionViewModelTests
{
    private static readonly PlayerCandidate Max = Candidate("Max", "Mustermann", PlayerCandidateGroup.Eligible, "P-1");
    private static readonly PlayerCandidate Erika = Candidate("Erika", "Beispiel", PlayerCandidateGroup.Eligible,
        usedAt: new NotLocalized("host 1"));
    private static readonly PlayerCandidate Karl = Candidate("Karl", "Ersatz", PlayerCandidateGroup.StandIn);
    private static readonly PlayerCandidate Jurgen = Candidate("Jürgen", "Müller", PlayerCandidateGroup.Other);
    private static readonly PlayerCandidate Otto = Candidate("Otto", "Fremd", PlayerCandidateGroup.Other);

    [Fact]
    public void Constructor_Candidates_GroupedWithoutOtherPlayers()
    {
        var selection = Create();

        Assert.Equal([Max, Erika], selection.EligiblePlayers);
        Assert.Equal([Karl], selection.StandInPlayers);
        Assert.Empty(selection.OtherPlayers);
        Assert.True(selection.ShowsOtherPlayersHint);
        Assert.False(selection.IsSubstitute);
    }

    [Fact]
    public void SearchText_OneLetter_NoOtherPlayers()
    {
        var selection = Create();

        selection.SearchText = "m";

        Assert.Equal([Max], selection.EligiblePlayers);
        Assert.Empty(selection.OtherPlayers);
        Assert.True(selection.ShowsOtherPlayersHint);
    }

    [Theory]
    [InlineData("muller")]
    [InlineData("MÜLLER")]
    [InlineData("Müller Jürgen")]
    [InlineData(" jürgen müll ")]
    public void SearchText_NameIgnoringCaseAndAccents_FindsOtherPlayer(string search)
    {
        var selection = Create();

        selection.SearchText = search;

        Assert.Equal([Jurgen], selection.OtherPlayers);
        Assert.False(selection.ShowsOtherPlayersHint);
    }

    [Fact]
    public void SearchText_PassNumber_FindsPlayer()
    {
        var selection = Create();

        selection.SearchText = "P-1";

        Assert.Equal([Max], selection.EligiblePlayers);
        Assert.False(selection.HasNoEligiblePlayers);
    }

    [Fact]
    public void SearchText_NoMatch_NoEligiblePlayers()
    {
        var selection = Create();

        selection.SearchText = "xyz";

        Assert.True(selection.HasNoEligiblePlayers);
        Assert.False(selection.HasStandInPlayers);
    }

    [Fact]
    public async Task ChooseCommand_Player_ClosesWithPlayer()
    {
        var selection = Create();

        selection.ChooseCommand.Execute(Max);

        Assert.Equal(new PlayerSelection(Max.Id, null, null, false), await selection.Result);
    }

    [Fact]
    public void ChooseCommand_UsedPlayer_StaysOpen()
    {
        var selection = Create();

        selection.ChooseCommand.Execute(Erika);

        Assert.False(selection.Result.IsCompleted);
    }

    [Fact]
    public async Task ChooseAsStandInCommand_Player_ClosesWithMarkerE()
    {
        var selection = Create();

        selection.ChooseAsStandInCommand.Execute(Karl);

        Assert.Equal(StandInMarker.FromOtherTeam, (await selection.Result)?.StandIn);
    }

    [Fact]
    public async Task ChooseAsUnmarkedStandInCommand_Player_ClosesAsUnmarkedStandIn()
    {
        var selection = Create();

        selection.ChooseAsUnmarkedStandInCommand.Execute(Karl);

        Assert.Equal(StandInMarker.Unmarked, (await selection.Result)?.StandIn);
    }

    [Fact]
    public async Task ChooseAsHigherStandInCommand_Player_ClosesWithMarkerOE()
    {
        var selection = Create();

        selection.ChooseAsHigherStandInCommand.Execute(Karl);

        Assert.Equal(StandInMarker.FromHigherTeam, (await selection.Result)?.StandIn);
    }

    [Fact]
    public async Task ChooseCommand_SubstituteWithFromThrow_ResultWithRemark()
    {
        var selection = Create(replacedPlayerName: "Max Mustermann");
        selection.FromThrow = 61;

        selection.ChooseCommand.Execute(Karl);

        Assert.True(selection.IsSubstitute);
        Assert.Equal(new PlayerSelection(Karl.Id, null, 61, true), await selection.Result);
    }

    [Fact]
    public async Task ChooseCommand_SubstituteInWarmUp_ResultWithRemarkWithoutThrow()
    {
        var selection = Create(replacedPlayerName: "Max Mustermann");
        selection.FromThrow = 1;
        selection.InWarmUp = true;

        selection.ChooseCommand.Execute(Karl);

        Assert.Null(selection.FromThrow);
        Assert.Equal("PlayerSelectionView.AppendWarmUpRemark", selection.AppendRemarkLabel?.Get(new NoopLocalizer()));
        Assert.Equal(new PlayerSelection(Karl.Id, null, null, true, InWarmUp: true), await selection.Result);
    }

    [Fact]
    public async Task ChooseCommand_SubstituteRemarkUnchecked_NoRemark()
    {
        var selection = Create(replacedPlayerName: "Max Mustermann");
        selection.FromThrow = 61;
        selection.AppendRemark = false;

        selection.ChooseCommand.Execute(Karl);

        Assert.Equal(new PlayerSelection(Karl.Id, null, 61, false), await selection.Result);
    }

    [Fact]
    public async Task ChooseCommand_SubstituteWithoutFromThrow_NoRemark()
    {
        var selection = Create(replacedPlayerName: "Max Mustermann");

        selection.ChooseCommand.Execute(Karl);

        Assert.Equal(new PlayerSelection(Karl.Id, null, null, false), await selection.Result);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(121)]
    [InlineData(60.5)]
    public void ChooseCommand_SubstituteFromThrowInvalid_ErrorAndStaysOpen(double fromThrow)
    {
        var selection = Create(replacedPlayerName: "Max Mustermann");
        selection.FromThrow = (decimal)fromThrow;

        selection.ChooseCommand.Execute(Karl);

        Assert.False(selection.Result.IsCompleted);
        Assert.Equal("PlayerSelectionView.FromThrowInvalid", selection.FromThrowError?.Get(new NoopLocalizer()));
        selection.FromThrow = 60;
        Assert.Null(selection.FromThrowError);
    }

    [Fact]
    public async Task CancelCommand_Execute_ResultNull()
    {
        var selection = Create();

        selection.CancelCommand.Execute(null);

        Assert.Null(await selection.Result);
    }

    private static PlayerSelectionViewModel Create(string? replacedPlayerName = null)
    {
        return new PlayerSelectionViewModel(
            new NotLocalized("Player for host 2"),
            "KSV Musterstadt I · Landesklasse",
            new NotLocalized("With playing right"),
            [Max, Erika, Karl, Jurgen, Otto],
            replacedPlayerName,
            throwsPerPlayer: 120);
    }

    private static PlayerCandidate Candidate(string firstName, string lastName, PlayerCandidateGroup group, string? passNumber = null,
        ILocalizable? usedAt = null)
    {
        return new PlayerCandidate(Guid.CreateVersion7(), firstName, lastName, passNumber, new DateOnly(1990, 5, 17), null, group, null, usedAt);
    }
}
