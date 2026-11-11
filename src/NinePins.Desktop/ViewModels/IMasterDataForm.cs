using NinePins.Desktop.I18n;

namespace NinePins.Desktop.ViewModels;

/// <summary>
/// the form of a master data category, as far as the shared frame needs it
/// </summary>
public interface IMasterDataForm
{
    /// <summary>
    /// header of the form: the name, e.g. "New player" while none is entered; also the title of a new entry in
    /// the list
    /// </summary>
    ILocalizable Heading { get; }
}
