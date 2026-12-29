using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Platform;
using Microsoft.Extensions.Logging;
using NinePins.Desktop.ViewModels;
using NinePins.Desktop.Views;

namespace NinePins.Desktop.Infrastructure;

/// <summary>
/// keeps the open live score windows by report id (ADR-0022): one window per report, an open window never switches
/// to another report (Q102, Q104). Must be used on the UI thread.
/// </summary>
/// <remarks>
/// the windows are not owned by the main window (an owned window would be minimized with it and stay in front of
/// it); they are closed with the main window by the shutdown mode of the app
/// </remarks>
internal sealed class LiveScoreWindows : ILiveScoreWindows
{
    private readonly Dictionary<Guid, LiveScoreWindow> _open = [];
    private readonly Func<LiveScoreViewModel> _createViewModel;
    private readonly AppSettings _settings;
    private readonly ILogger<LiveScoreWindows> _log;

    public LiveScoreWindows(Func<LiveScoreViewModel> createViewModel, AppSettings settings, ILogger<LiveScoreWindows> log)
    {
        ArgumentNullException.ThrowIfNull(createViewModel);
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(log);

        _createViewModel = createViewModel;
        _settings = settings;
        _log = log;
    }

    public void Show(Guid reportId)
    {
        if (_open.TryGetValue(reportId, out var open))
        {
            open.BringToFront();
            return;
        }

        var viewModel = _createViewModel();
        var window = new LiveScoreWindow { DataContext = viewModel };
        var screen = MainScreen();
        WindowPlacementTracker.Attach(
            window,
            // only the first window: another one would cover it, e.g. on the projector (Q104)
            _open.Count == 0 ? _settings.LiveScoreWindow : null,
            frame => screen is null ? null : LiveScorePlacement.Calculate(ScreenArea.Of(screen), frame),
            placement => _settings.LiveScoreWindow = placement);
        viewModel.CloseRequested += (_, _) => window.Close();
        window.Closed += (_, _) =>
        {
            viewModel.Close();
            _open.Remove(reportId);
            _log.LogInformation("Live score window of match report {Id} closed", reportId);
        };
        // last: a failure before it would leave a view model that follows the report without a window
        viewModel.Open(reportId);
        _open.Add(reportId, window);
        window.Show();
        _log.LogInformation("Live score window of match report {Id} opened", reportId);
    }

    /// <summary>
    /// screen of the main window; the live score opens there if it cannot open where it was closed last (Q103)
    /// </summary>
    private static Screen? MainScreen()
    {
        var mainWindow = (Application.Current?.ApplicationLifetime as IClassicDesktopStyleApplicationLifetime)?.MainWindow;
        return mainWindow is null ? null : mainWindow.Screens.ScreenFromWindow(mainWindow) ?? mainWindow.Screens.Primary;
    }
}
