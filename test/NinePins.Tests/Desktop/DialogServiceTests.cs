using NinePins.Desktop.I18n;
using NinePins.Desktop.Infrastructure;
using NinePins.Desktop.ViewModels;

namespace NinePins.Tests.Desktop;

public class DialogServiceTests
{
    private readonly DialogService _dialogs = new(new FakeClipboard(), new NoopLocalizer());

    [Fact]
    public void ShowAsync_NoMessageBoxOpen_ShowsIt()
    {
        var box = CreateBox();

        var result = _dialogs.ShowAsync(box);

        Assert.Same(box, _dialogs.Current);
        Assert.True(_dialogs.IsOpen);
        Assert.False(result.IsCompleted);
    }

    [Fact]
    public async Task ShowAsync_ButtonChosen_ReturnsButtonAndCloses()
    {
        var box = CreateBox();
        var result = _dialogs.ShowAsync(box);

        box.ChooseCommand.Execute(box.Buttons[0]);

        Assert.Same(box.Buttons[0], await result);
        Assert.Null(_dialogs.Current);
        Assert.False(_dialogs.IsOpen);
    }

    [Fact]
    public async Task ShowAsync_SecondWhileFirstOpen_ShownAfterFirstIsClosed()
    {
        var first = CreateBox();
        var second = CreateBox();
        var firstResult = _dialogs.ShowAsync(first);
        var secondResult = _dialogs.ShowAsync(second);

        Assert.Same(first, _dialogs.Current);

        first.ChooseCommand.Execute(first.Buttons[0]);
        await firstResult;

        Assert.Same(second, _dialogs.Current);
        second.ChooseCommand.Execute(second.Buttons[0]);
        await secondResult;
        Assert.False(_dialogs.IsOpen);
    }

    [Fact]
    public void ShowAsync_IsOpenChanges_RaisesPropertyChanged()
    {
        var changed = new List<string?>();
        _dialogs.PropertyChanged += (_, e) => changed.Add(e.PropertyName);

        _ = _dialogs.ShowAsync(CreateBox());

        Assert.Contains(nameof(DialogService.Current), changed);
        Assert.Contains(nameof(DialogService.IsOpen), changed);
    }

    [Fact]
    public async Task ShowAsync_DialogWithResult_ShownUntilClosedAndReturnsResult()
    {
        var dialog = new TextDialog();

        var result = _dialogs.ShowAsync(dialog);

        Assert.Same(dialog, _dialogs.Current);
        dialog.Answer("done");
        Assert.Equal("done", await result);
        Assert.False(_dialogs.IsOpen);
    }

    [Fact]
    public async Task ShowAsync_MessageBoxWhileDialogOpen_ShownAfterDialog()
    {
        var dialog = new TextDialog();
        var box = CreateBox();
        var dialogResult = _dialogs.ShowAsync(dialog);
        var boxResult = _dialogs.ShowAsync(box);

        dialog.Answer("done");
        await dialogResult;

        Assert.Same(box, _dialogs.Current);
        box.ChooseCommand.Execute(box.Buttons[0]);
        await boxResult;
        Assert.False(_dialogs.IsOpen);
    }

    private sealed class TextDialog : DialogViewModel<string>
    {
        public void Answer(string text) => Close(text);
    }

    private static MessageBoxViewModel CreateBox()
    {
        return new MessageBoxViewModel(MessageBoxKind.Information, new NotLocalized("Title"), new NotLocalized("Message"), [MessageBoxButton.Ok()]);
    }
}
