using NinePins.Desktop.I18n;

namespace NinePins.Desktop.ViewModels;

/// <summary>
/// an entry of a selection list for a stored entity, e.g. a season or an association, shown by its name
/// </summary>
public sealed record EntityChoice(Guid Id, string Name) : IChoice
{
    public ILocalizable Text => new NotLocalized(Name);
}
