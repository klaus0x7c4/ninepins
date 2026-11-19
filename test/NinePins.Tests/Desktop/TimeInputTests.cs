using NinePins.Desktop.ViewModels;

namespace NinePins.Tests.Desktop;

public class TimeInputTests
{
    [Theory]
    [InlineData("13:05", 13, 5)]
    [InlineData("13.05", 13, 5)]
    [InlineData(" 9:5 ", 9, 5)]
    [InlineData("1305", 13, 5)]
    [InlineData("905", 9, 5)]
    [InlineData("13", 13, 0)]
    [InlineData("0", 0, 0)]
    [InlineData("23:59", 23, 59)]
    public void TryParse_Time_Parsed(string text, int hour, int minute)
    {
        Assert.True(TimeInput.TryParse(text, out var time));
        Assert.Equal(new TimeOnly(hour, minute), time);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  ")]
    public void TryParse_Empty_NoTime(string? text)
    {
        Assert.True(TimeInput.TryParse(text, out var time));
        Assert.Null(time);
    }

    [Theory]
    [InlineData("24:00")]
    [InlineData("13:60")]
    [InlineData("abc")]
    [InlineData("1:2:3")]
    [InlineData("13:")]
    [InlineData("12345")]
    [InlineData("-1")]
    public void TryParse_NoTime_False(string text)
    {
        Assert.False(TimeInput.TryParse(text, out _));
    }

    [Fact]
    public void Format_Time_HoursAndMinutes()
    {
        Assert.Equal("09:05", TimeInput.Format(new TimeOnly(9, 5, 30)));
        Assert.Equal(string.Empty, TimeInput.Format(null));
    }
}
