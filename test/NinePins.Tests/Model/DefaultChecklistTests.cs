using NinePins.Contracts;

namespace NinePins.Tests.Model;

public class DefaultChecklistTests
{
    [Fact]
    public void ItemTexts_Always_SixItemsOfTheExcelReport()
    {
        Assert.Equal(
            ["Bahn/Kugelmaterial in Ordnung", "Pässe in Ordnung", "Protest", "Verletzung", "Verwarnung", "Sonstiges"],
            DefaultChecklist.ItemTexts);
    }

    [Fact]
    public void AddTo_AssociationWithItem_DefaultItemsAfterIt()
    {
        var association = new Association("Testkegelverband");
        association.AddChecklistItem("Eigener Punkt");

        DefaultChecklist.AddTo(association);

        Assert.Equal(7, association.ChecklistItems.Count);
        Assert.Equal("Eigener Punkt", association.ChecklistItems[0].Text);
        Assert.Equal(DefaultChecklist.ItemTexts, association.ChecklistItems.Skip(1).Select(item => item.Text));
        Assert.Equal(Enumerable.Range(1, 7), association.ChecklistItems.Select(item => item.Number));
    }

    [Fact]
    public void ItemTexts_Always_WithinTheMaximumLength()
    {
        Assert.All(DefaultChecklist.ItemTexts, text => Assert.InRange(text.Length, 1, ChecklistTemplateItem.MaxTextLength));
    }
}
