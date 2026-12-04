using NinePins.Contracts.MatchReports;

namespace NinePins.Tests.MatchReports;

public class SubstitutionRemarkTests
{
    [Fact]
    public void Format_Names_UsualWording()
    {
        Assert.Equal("Erika Beispiel für Max Mustermann ab Wurf 61.", SubstitutionRemark.Format("Erika Beispiel", "Max Mustermann", 61));
    }

    [Fact]
    public void FormatWarmUp_Names_InDerEinspielzeit()
    {
        Assert.Equal("Erika Beispiel für Max Mustermann in der Einspielzeit.", SubstitutionRemark.FormatWarmUp("Erika Beispiel", "Max Mustermann"));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  \n")]
    public void AppendTo_NoRemarks_OnlyTheLine(string? remarks)
    {
        Assert.Equal("B für A ab Wurf 5.", SubstitutionRemark.AppendTo(remarks, "B für A ab Wurf 5."));
    }

    [Fact]
    public void AppendTo_Remarks_NewLastLine()
    {
        Assert.Equal("Bahn 3 gesperrt.\nB für A ab Wurf 5.", SubstitutionRemark.AppendTo("Bahn 3 gesperrt.\n", "B für A ab Wurf 5."));
    }
}
