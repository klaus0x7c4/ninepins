using NinePins.Desktop.Infrastructure;

namespace NinePins.Tests.Desktop;

/// <summary>
/// remembers the text instead of using the clipboard of the operating system
/// </summary>
internal sealed class FakeClipboard : IClipboardService
{
    public string? Text { get; private set; }

    public Task SetTextAsync(string text)
    {
        Text = text;
        return Task.CompletedTask;
    }
}
