using System.Globalization;
using Microsoft.Extensions.Logging;
using NinePins.Contracts.MatchReports;
using NinePins.Desktop.I18n;
using NinePins.Desktop.Infrastructure;
using OfficeIMO;
using OfficeIMO.Excel;
using OfficeIMO.Excel.Pdf;
using OfficeIMO.Pdf;

namespace NinePins.Desktop.Documents;

/// <summary>
/// a printed document of a match (ADR-0023): an xlsx template filled with the values of the report and rendered as PDF
/// </summary>
public abstract class MatchDocument
{
    // shipped with the app under the names used in the templates, so the PDF looks the same on every PC; Liberation
    // has the character widths of Arial and Times New Roman
    private static readonly PdfEmbeddedFontFamily Sans = LoadFont("Arial", "LiberationSans");
    private static readonly PdfEmbeddedFontFamily Serif = LoadFont("Times New Roman", "LiberationSerif");

    private readonly ILogger _log;
    private readonly ILogger<LocalizerBase> _localizerLog;

    private protected MatchDocument(ILogger log, ILogger<LocalizerBase> localizerLog, AppVersion version)
    {
        ArgumentNullException.ThrowIfNull(log);
        ArgumentNullException.ThrowIfNull(localizerLog);
        ArgumentNullException.ThrowIfNull(version);
        _log = log;
        _localizerLog = localizerLog;
        Version = version;
    }

    private protected AppVersion Version { get; }

    /// <summary>
    /// name of the document in the title of the PDF, e.g. "Spielbericht"
    /// </summary>
    private protected abstract string DocumentName { get; }

    /// <summary>
    /// follows the team names in the file name, so the documents of a match do not replace each other
    /// </summary>
    private protected virtual string FileNameSuffix => string.Empty;

    /// <summary>
    /// saves the document as PDF/A-2u in <paramref name="directory"/>; an existing PDF of the match is replaced
    /// </summary>
    /// <returns>path of the PDF, e.g. "2026-09-26 KSV Musterstadt I - SV Beispielhausen II (3f9a1c).pdf"</returns>
    /// <exception cref="IOException">the file cannot be written, e.g. it is open in a PDF program</exception>
    public string SavePdf(MatchReport report, string directory)
    {
        ArgumentNullException.ThrowIfNull(report);
        ArgumentException.ThrowIfNullOrWhiteSpace(directory);

        // team names are not unique, e.g. women and men on the same day; the end of the id is random, its start a timestamp
        var shortId = report.Id.ToString()[^6..];
        var name = string.Create(CultureInfo.InvariantCulture,
            $"{report.Date:yyyy-MM-dd} {report.HostTeam.TeamName} - {report.GuestTeam.TeamName}{FileNameSuffix} ({shortId}).pdf");
        var file = Path.Combine(directory, string.Join('_', name.Split(Path.GetInvalidFileNameChars())));

        var pdf = CreatePdf(report);
        Directory.CreateDirectory(directory);
        File.WriteAllBytes(file, pdf);
        return file;
    }

    internal byte[] CreatePdf(MatchReport report)
    {
        using var document = Fill(report);
        return Render(document, CreatePdfOptions(report));
    }

    /// <summary>
    /// the template filled with the values of <paramref name="report"/>
    /// </summary>
    internal abstract ExcelDocument Fill(MatchReport report);

    /// <summary>
    /// renders <paramref name="document"/> as PDF/A-2u for archiving; as plain PDF if that is not possible, e.g.
    /// because a font cannot be embedded: a document without PDF/A is better than none
    /// </summary>
    internal byte[] Render(ExcelDocument document, PdfCreateOptions options)
    {
        try
        {
            return ToPdf(document, options.Clone().PdfA(PdfComplianceProfile.PdfA2U, options.Language ?? "de-DE"));
        }
        catch (OfficeConversionException exception)
        {
            // the message names the missing requirements and fonts, not the text of the report
            _log.LogWarning("{Document} saved as plain PDF, PDF/A not possible: {Reason}", GetType().Name, exception.Message);
            return ToPdf(document, options);
        }
    }

    /// <summary>
    /// renders an empty template, so the code and the fonts are loaded and the first document of the user is
    /// created faster
    /// </summary>
    internal static byte[] RenderEmptyTemplate()
    {
        using var document = LoadTemplate("MatchReport.Throws120");
        // loads the code that writes the cells as well
        Put(document.Sheets[0], "A3", " ");
        var options = new PdfCreateOptions();
        RegisterFonts(options);
        return ToPdf(document, options.PdfA(PdfComplianceProfile.PdfA2U, "de-DE"));
    }

    private static byte[] ToPdf(ExcelDocument document, PdfCreateOptions options)
    {
        using var pdf = new MemoryStream();
        document.SaveAsPdf(pdf, new ExcelPdfExportOptions { PdfOptions = options });
        return pdf.ToArray();
    }

    /// <summary>
    /// the document properties of the PDF; only names of teams, no persons
    /// </summary>
    internal PdfCreateOptions CreatePdfOptions(MatchReport report)
    {
        var culture = CultureInfo.GetCultureInfo(report.CultureName);
        var matchType = CreateTexts(report).Get(report.MatchType);
        var options = new PdfCreateOptions
        {
            Language = report.CultureName,
            Properties = new PdfDocumentProperties
            {
                Title = WithoutControlCharacters(string.Create(culture, $"{DocumentName} {report.HostTeam.TeamName} - {report.GuestTeam.TeamName}, {report.Date:dd.MM.yyyy}")),
                Author = WithoutControlCharacters(report.HostTeam.TeamName),
                Subject = string.IsNullOrWhiteSpace(report.LeagueName) ? matchType : $"{matchType}, {WithoutControlCharacters(report.LeagueName)}",
                // OfficeIMO cannot set the creator application
                Keywords = Version.DisplayText,
            },
        };
        RegisterFonts(options);
        return options;
    }

    private static void RegisterFonts(PdfCreateOptions options)
    {
        options.RegisterNamedFontFamily(Sans);
        options.RegisterNamedFontFamily(Serif);
        // also the default fonts: OfficeIMO would embed the ones of the system
        options.RegisterFontFamily(PdfStandardFont.Helvetica, Sans);
        options.RegisterFontFamily(PdfStandardFont.TimesRoman, Serif);
    }

    private static PdfEmbeddedFontFamily LoadFont(string familyName, string fileName)
    {
        return new PdfEmbeddedFontFamily(familyName, Read("Regular"), Read("Bold"), null, null);

        byte[] Read(string style)
        {
            var name = $"NinePins.Desktop.DocumentFonts.{fileName}-{style}.ttf";
            using var resource = typeof(MatchDocument).Assembly.GetManifestResourceStream(name)
                ?? throw new FileNotFoundException("Font not embedded", name);
            using var font = new MemoryStream();
            resource.CopyTo(font);
            return font.ToArray();
        }
    }

    private protected static ExcelDocument LoadTemplate(string name)
    {
        var resourceName = $"NinePins.Desktop.Templates.{name}.xlsx";
        using var template = typeof(MatchDocument).Assembly.GetManifestResourceStream(resourceName)
            ?? throw new FileNotFoundException("Template not embedded", resourceName);
        return ExcelDocument.Load(template, new ExcelLoadOptions());
    }

    /// <summary>
    /// texts in the language of the report, independent of the UI language (Q41)
    /// </summary>
    private protected Localizer CreateTexts(MatchReport report)
    {
        return new Localizer(_localizerLog) { CurrentUICulture = CultureInfo.GetCultureInfo(report.CultureName) };
    }

    private protected static void Put(ExcelSheet sheet, string address, string? text)
    {
        if (!string.IsNullOrEmpty(text))
        {
            sheet.Cell(address).Value(WithoutControlCharacters(text));
        }
    }

    private protected static void Put(ExcelSheet sheet, string address, int? number)
    {
        if (number is { } value)
        {
            sheet.Cell(address).Value(value);
        }
    }

    /// <summary>
    /// OfficeIMO rejects control characters, e.g. in pasted texts
    /// </summary>
    private protected static string WithoutControlCharacters(string text)
    {
        return string.Concat(text.Where(c => c is '\n' or '\t' || !char.IsControl(c)));
    }
}
