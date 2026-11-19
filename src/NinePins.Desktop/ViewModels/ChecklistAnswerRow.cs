using CommunityToolkit.Mvvm.Input;
using NinePins.Contracts.MatchReports;
using NinePins.Desktop.I18n;

namespace NinePins.Desktop.ViewModels;

/// <summary>
/// a yes/no question of the checklist in the area "Finish": an item copied from the association
/// (<paramref name="ItemNumber"/>) or "referee OK" of a team (<paramref name="Side"/>)
/// </summary>
/// <param name="Answer">null: not answered</param>
public sealed record ChecklistAnswerRow(int? ItemNumber, MatchSide? Side, ILocalizable Text, bool? Answer, bool IsEditable)
{
    public bool IsYes => Answer == true;

    public bool IsNo => Answer == false;

    // on the row, so the template needs no binding to the parent view, which fails while the rows are rebuilt

    public IRelayCommand<ChecklistAnswerRow>? AnswerYesCommand { get; init; }

    public IRelayCommand<ChecklistAnswerRow>? AnswerNoCommand { get; init; }
}
