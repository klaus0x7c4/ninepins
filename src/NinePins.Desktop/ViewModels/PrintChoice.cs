namespace NinePins.Desktop.ViewModels;

/// <summary>
/// result of the dialog <see cref="PrintViewModel"/>
/// </summary>
/// <param name="PrinterName">null: open the document as PDF instead of printing it</param>
public sealed record PrintChoice(string? PrinterName, int Copies);
