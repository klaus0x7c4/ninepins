using OfficeIMO.Pdf;

namespace NinePins.Tests.Desktop;

/// <summary>
/// checks of the visible content of a PDF
/// </summary>
internal static class PdfAssert
{
    // points; letters overlap a little by kerning
    private const double Tolerance = 0.5;

    /// <summary>
    /// no text of the first page runs into another one; the extracted text cannot show that, it also contains the
    /// letters that are cut off
    /// </summary>
    public static void TextsDoNotOverlap(PdfDocument pdf)
    {
        var letters = pdf.Render.Interactions(1).TextRegions
            .Where(region => !string.IsNullOrWhiteSpace(region.Text)).Select(region => region.Quad).ToList();
        Assert.NotEmpty(letters);
        Assert.DoesNotContain(letters, letter => letters.Any(next =>
            letter.Left < next.Left && next.Left < letter.Right - Tolerance
            && letter.Top < next.Bottom - Tolerance && next.Top < letter.Bottom - Tolerance));
    }
}
