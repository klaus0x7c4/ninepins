using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using NinePins.Desktop.I18n;
using OfficeIMO.Printing;

namespace NinePins.Desktop.ViewModels;

/// <summary>
/// dialog to choose the printer and, for the match report, the number of copies; the document can also be opened as
/// PDF, e.g. if no printer is installed. The result is null if the user cancels.
/// </summary>
public sealed partial class PrintViewModel : DialogViewModel<PrintChoice?>
{
    private const int MaxCopies = 20;

    /// <param name="heading">e.g. "Print match report"</param>
    /// <param name="printers">the printers to choose from; the default printer or the only one is preselected</param>
    /// <param name="asksCopies">false: always one copy</param>
    public PrintViewModel(ILocalizable heading, IReadOnlyList<PrinterInfo> printers, bool asksCopies)
    {
        ArgumentNullException.ThrowIfNull(heading);
        ArgumentNullException.ThrowIfNull(printers);

        Heading = heading;
        Printers = [.. printers.Select(printer => printer.Name)];
        // no guess: with e.g. "Fax" preselected, Enter would send the document there
        SelectedPrinter = printers.FirstOrDefault(printer => printer.IsDefault)?.Name ?? (Printers.Count == 1 ? Printers[0] : null);
        AsksCopies = asksCopies;
    }

    public ILocalizable Heading { get; }

    public IReadOnlyList<string> Printers { get; }

    public bool HasPrinters => Printers.Count > 0;

    public bool AsksCopies { get; }

    /// <summary>
    /// <see cref="MaxCopies"/> as decimal for the NumericUpDown control
    /// </summary>
    public static decimal MaximumCopies => MaxCopies;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(PrintCommand))]
    public partial string? SelectedPrinter { get; set; }

    /// <summary>
    /// decimal, because the NumericUpDown control works with decimals; null while the box is empty
    /// </summary>
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(PrintCommand))]
    public partial decimal? Copies { get; set; } = 1;

    private bool CanPrint => SelectedPrinter is not null
        && Copies is >= 1 and <= MaxCopies && Copies == decimal.Truncate(Copies.Value);

    [RelayCommand(CanExecute = nameof(CanPrint))]
    private void Print() => Close(new PrintChoice(SelectedPrinter, (int)Copies.GetValueOrDefault()));

    [RelayCommand]
    private void OpenPdf() => Close(new PrintChoice(null, 1));

    [RelayCommand]
    private void Cancel() => Close(null);
}
