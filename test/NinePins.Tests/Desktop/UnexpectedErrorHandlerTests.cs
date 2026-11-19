using Microsoft.Extensions.Logging.Abstractions;
using NinePins.Desktop.I18n;
using NinePins.Desktop.Infrastructure;
using NinePins.Desktop.ViewModels;

namespace NinePins.Tests.Desktop;

public class UnexpectedErrorHandlerTests
{
    private static readonly AppVersion Version = new("0.4.0-dev+7f561d0c3a9b");

    private readonly RecordingDialogs _dialogs = new();
    private readonly UnexpectedErrorHandler _handler;

    public UnexpectedErrorHandlerTests()
    {
        var time = new FixedTimeProvider(new DateTimeOffset(2026, 11, 5, 14, 32, 10, TimeSpan.FromHours(1)));
        _handler = new UnexpectedErrorHandler(_dialogs, Version, new SupportInfo(Version, TestPages.Paths), time, NullLogger<UnexpectedErrorHandler>.Instance);
    }

    [Fact]
    public async Task HandleAsync_Exception_ShowsErrorWithVersionAndDetails()
    {
        await _handler.HandleAsync(new InvalidOperationException("Sequence contains no matching element"));

        var box = Assert.Single(_dialogs.Shown);
        Assert.Equal(MessageBoxKind.Error, box.Kind);
        Assert.StartsWith("NinePins 0.4.0-dev (7f561d0) · ", box.Footnote, StringComparison.Ordinal);
        Assert.NotNull(box.Details);
        Assert.StartsWith("Version: NinePins 0.4.0-dev (7f561d0)", box.Details, StringComparison.Ordinal);
        Assert.Contains("Time: 2026-11-05 14:32:10 +01:00", box.Details, StringComparison.Ordinal);
        Assert.Contains("System.InvalidOperationException: Sequence contains no matching element", box.Details, StringComparison.Ordinal);
    }

    [Fact]
    public async Task ShowAsync_ErrorWhileErrorMessageOpen_SecondNotShown()
    {
        _dialogs.KeepOpen = true;
        var first = _handler.ShowAsync(new InvalidOperationException("first"));

        await _handler.ShowAsync(new InvalidOperationException("second"));

        Assert.Single(_dialogs.Shown);
        _dialogs.Close();
        await first;
    }

    [Fact]
    public async Task ShowAsync_AfterErrorMessageClosed_NextErrorShownAgain()
    {
        await _handler.ShowAsync(new InvalidOperationException("first"));

        await _handler.ShowAsync(new InvalidOperationException("second"));

        Assert.Equal(2, _dialogs.Shown.Count);
    }

    [Fact]
    public async Task ShowAsync_DialogThrows_DoesNotThrow()
    {
        _dialogs.Throw = true;

        await _handler.ShowAsync(new InvalidOperationException("test"));
    }

    /// <summary>
    /// records the message boxes; chooses the first button at once unless <see cref="KeepOpen"/>
    /// </summary>
    private sealed class RecordingDialogs : IDialogService
    {
        private TaskCompletionSource<MessageBoxButton>? _open;

        public List<MessageBoxViewModel> Shown { get; } = [];

        public bool KeepOpen { get; set; }

        public bool Throw { get; set; }

        public Task<Stream?> OpenImageAsync(ILocalizable title) => throw new NotSupportedException();

        public Task<TResult> ShowAsync<TResult>(DialogViewModel<TResult> dialog)
        {
            if (Throw)
            {
                throw new InvalidOperationException("dialog failed");
            }

            var messageBox = Assert.IsType<MessageBoxViewModel>(dialog);
            Shown.Add(messageBox);
            if (!KeepOpen)
            {
                return (Task<TResult>)(object)Task.FromResult(messageBox.Buttons[0]);
            }

            _open = new TaskCompletionSource<MessageBoxButton>();
            return (Task<TResult>)(object)_open.Task;
        }

        public void Close() => _open?.SetResult(Shown[^1].Buttons[0]);
    }
}
