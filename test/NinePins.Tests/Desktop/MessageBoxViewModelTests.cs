using NinePins.Desktop.I18n;
using NinePins.Desktop.Infrastructure;
using NinePins.Desktop.ViewModels;

namespace NinePins.Tests.Desktop;

public class MessageBoxViewModelTests
{
    private static readonly ILocalizable Title = new NotLocalized("Title");
    private static readonly ILocalizable Message = new NotLocalized("Message");

    [Fact]
    public void Constructor_NoButtons_Throws()
    {
        Assert.Throws<ArgumentException>(() => new MessageBoxViewModel(MessageBoxKind.Information, Title, Message, []));
    }

    [Fact]
    public void Constructor_TwoDefaultButtons_Throws()
    {
        var first = new MessageBoxButton(new NotLocalized("A")) { IsDefault = true };
        var second = new MessageBoxButton(new NotLocalized("B")) { IsDefault = true };

        Assert.Throws<ArgumentException>(() => new MessageBoxViewModel(MessageBoxKind.Question, Title, Message, [first, second]));
    }

    [Theory]
    [InlineData(MessageBoxKind.Information)]
    [InlineData(MessageBoxKind.Question)]
    [InlineData(MessageBoxKind.Warning)]
    [InlineData(MessageBoxKind.Error)]
    public void Constructor_Kind_ExactlyOneKindFlagSet(MessageBoxKind kind)
    {
        var box = new MessageBoxViewModel(kind, Title, Message, [MessageBoxButton.Ok()]);

        bool[] flags = [box.IsInformation, box.IsQuestion, box.IsWarning, box.IsError];
        Assert.Single(flags, f => f);
    }

    [Fact]
    public async Task ChooseCommand_Button_CompletesResultWithButton()
    {
        var discard = new MessageBoxButton(new NotLocalized("Discard")) { IsDestructive = true };
        var correct = new MessageBoxButton(new NotLocalized("Correct")) { IsDefault = true, IsCancel = true };
        var box = new MessageBoxViewModel(MessageBoxKind.Warning, Title, Message, [discard, correct]);

        box.ChooseCommand.Execute(discard);

        Assert.Same(discard, await box.Result);
    }

    [Fact]
    public void ChooseCommand_ForeignButton_Throws()
    {
        var box = new MessageBoxViewModel(MessageBoxKind.Information, Title, Message, [MessageBoxButton.Ok()]);

        Assert.Throws<ArgumentException>(() => box.ChooseCommand.Execute(MessageBoxButton.Ok()));
    }

    [Fact]
    public async Task CopyDetailsCommand_WithDetails_CopiesAndChangesButtonText()
    {
        var clipboard = new FakeClipboard();
        var box = new MessageBoxViewModel(MessageBoxKind.Error, Title, Message, [MessageBoxButton.Ok()])
        {
            Details = "System.Exception: test",
        };
        var dialogs = new DialogService(clipboard, new NoopLocalizer());
        _ = dialogs.ShowAsync(box);

        await box.CopyDetailsCommand.ExecuteAsync(null);

        Assert.Equal("System.Exception: test", clipboard.Text);
        Assert.True(box.DetailsCopied);
        Assert.Equal("MessageBoxView.DetailsCopied", box.CopyDetailsButtonText.Get(new NoopLocalizer()));
    }

    [Fact]
    public async Task CopyDetailsCommand_WithoutDetails_CopiesNothing()
    {
        var clipboard = new FakeClipboard();
        var box = new MessageBoxViewModel(MessageBoxKind.Error, Title, Message, [MessageBoxButton.Ok()]);
        _ = new DialogService(clipboard, new NoopLocalizer()).ShowAsync(box);

        await box.CopyDetailsCommand.ExecuteAsync(null);

        Assert.Null(clipboard.Text);
        Assert.False(box.DetailsCopied);
    }
}
