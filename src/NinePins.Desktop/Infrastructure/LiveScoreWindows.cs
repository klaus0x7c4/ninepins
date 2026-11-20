using Avalonia;
using Avalonia.Controls;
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
    private readonly ILogger<LiveScoreWindows> _log;

    public LiveScoreWindows(Func<LiveScoreViewModel> createViewModel, ILogger<LiveScoreWindows> log)
    {
        ArgumentNullException.ThrowIfNull(createViewModel);
        ArgumentNullException.ThrowIfNull(log);

        _createViewModel = createViewModel;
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
        if (screen is null)
        {
            window.WindowStartupLocation = WindowStartupLocation.CenterScreen;
        }
        else
        {
            window.WindowStartupLocation = WindowStartupLocation.Manual;
            Place(window, screen);
            // again once shown: the size was applied with the scaling of the screen the window was created on,
            // which differs on PCs with screens of different scaling
            window.Opened += (_, _) => Place(window, screen);
        }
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

    private static Screen? MainScreen()
    {
        var mainWindow = (Application.Current?.ApplicationLifetime as IClassicDesktopStyleApplicationLifetime)?.MainWindow;
        return mainWindow is null ? null : mainWindow.Screens.ScreenFromWindow(mainWindow) ?? mainWindow.Screens.Primary;
    }

    /// <summary>
    /// centered on <paramref name="screen"/> (the screen of the main window) with a 16:9 size that fits it (Q103)
    /// </summary>
    private static void Place(Window window, Screen screen)
    {
        var (size, position) = LiveScorePlacement.Calculate(screen.WorkingArea, screen.Scaling);
        // the position first: the window moves to the screen and takes over its scaling for the size
        window.Position = position;
        var frame = window.FrameSize is { } frameSize
            ? new Size(frameSize.Width - window.ClientSize.Width, frameSize.Height - window.ClientSize.Height)
            : default;
        window.Width = size.Width;
        window.Height = size.Height;
        // the whole window centered, with title bar and borders
        window.Position = new PixelPoint(
            position.X - (int)Math.Round(frame.Width * screen.Scaling / 2),
            position.Y - (int)Math.Round(frame.Height * screen.Scaling / 2));
    }
}
