using Avalonia.Controls;
using NinePins.Desktop.ViewModels;

namespace NinePins.Desktop.Views;

public partial class MainWindow : Window
{
    /// <summary>
    /// set once the current page agreed to be left; the second close request then closes the window
    /// </summary>
    private bool _canClose;

    public MainWindow()
    {
        InitializeComponent();
    }

    /// <summary>
    /// the current page saves its changes before the window closes, or keeps it open if the input is
    /// invalid (ADR-0016); the check is asynchronous, so the first close request is cancelled and
    /// repeated afterwards. Close requests during the check are cancelled and ignored
    /// (<see cref="MainViewModel.CanCloseAsync"/>); an exception reaches the global error handler (Q75)
    /// through the dispatcher and keeps the window open.
    /// </summary>
    protected override async void OnClosing(WindowClosingEventArgs e)
    {
        base.OnClosing(e);
        if (_canClose || e.Cancel || DataContext is not MainViewModel viewModel)
        {
            return;
        }

        e.Cancel = true;
        if (await viewModel.CanCloseAsync())
        {
            _canClose = true;
            Close();
        }
    }
}
