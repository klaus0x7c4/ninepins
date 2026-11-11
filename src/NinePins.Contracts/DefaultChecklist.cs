namespace NinePins.Contracts;

/// <summary>
/// checklist items a new association starts with: the items printed on the report of the Excel tool,
/// with its German texts (Q60, Q76, Q81); users can change them at the association
/// </summary>
public static class DefaultChecklist
{
    public static IReadOnlyList<string> ItemTexts { get; } =
    [
        "Bahn/Kugelmaterial in Ordnung",
        "Pässe in Ordnung",
        "Protest",
        "Verletzung",
        "Verwarnung",
        "Sonstiges",
    ];

    /// <summary>
    /// adds the default items to <paramref name="association"/>, after its existing items
    /// </summary>
    public static void AddTo(Association association)
    {
        ArgumentNullException.ThrowIfNull(association);

        foreach (var text in ItemTexts)
        {
            association.AddChecklistItem(text);
        }
    }
}
