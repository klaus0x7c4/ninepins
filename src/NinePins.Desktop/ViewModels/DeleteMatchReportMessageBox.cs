using NinePins.Desktop.I18n;

namespace NinePins.Desktop.ViewModels;

/// <summary>
/// asks before a report in progress is deleted (Q69), in the list of reports and in the report itself: the
/// message says that it cannot be undone; <see cref="Cancel"/> is the default
/// </summary>
public sealed class DeleteMatchReportMessageBox
{
    /// <param name="teams">"host – guest"</param>
    /// <param name="date">the date of the report as text</param>
    public DeleteMatchReportMessageBox(string teams, ILocalizable date)
    {
        ArgumentNullException.ThrowIfNull(teams);
        ArgumentNullException.ThrowIfNull(date);

        ViewModel = new MessageBoxViewModel(
            MessageBoxKind.Question,
            new Localized("MatchReportsView.DeleteTitle"),
            new Localized("MatchReportsView.DeleteQuestion", teams, date),
            [Delete, Cancel]);
    }

    public MessageBoxButton Delete { get; } = new(new Localized("MatchReportsView.Delete")) { IsDestructive = true };

    public MessageBoxButton Cancel { get; } = new(new Localized("Common.Cancel")) { IsDefault = true, IsCancel = true };

    public MessageBoxViewModel ViewModel { get; }
}
