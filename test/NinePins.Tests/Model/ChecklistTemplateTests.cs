using NinePins.Contracts;
using NinePins.Contracts.Validation;

namespace NinePins.Tests.Model;

public class ChecklistTemplateTests
{
    [Fact]
    public void AddChecklistItem_ThreeItems_NumberedInOrder()
    {
        var association = TestData.Association();

        association.AddChecklistItem("A");
        association.AddChecklistItem("B");
        association.AddChecklistItem("C");

        Assert.Equal([("A", 1), ("B", 2), ("C", 3)], association.ChecklistItems.Select(i => (i.Text, i.Number)));
    }

    [Fact]
    public void AddChecklistItem_EmptyText_ThrowsChecklistItemTextRequired()
    {
        var exception = Assert.Throws<DomainValidationException>(() => TestData.Association().AddChecklistItem(" "));

        Assert.Equal(ValidationError.ChecklistItemTextRequired, exception.Error);
    }

    [Fact]
    public void AddChecklistItem_TextTooLong_ThrowsChecklistItemTextTooLong()
    {
        var exception = Assert.Throws<DomainValidationException>(
            () => TestData.Association().AddChecklistItem(new string('x', ChecklistTemplateItem.MaxTextLength + 1)));

        Assert.Equal(ValidationError.ChecklistItemTextTooLong, exception.Error);
    }

    [Fact]
    public void RemoveChecklistItem_MiddleItem_FollowingItemsMoveUp()
    {
        var association = TestData.Association();
        association.AddChecklistItem("A");
        var b = association.AddChecklistItem("B");
        association.AddChecklistItem("C");

        Assert.True(association.RemoveChecklistItem(b));

        Assert.Equal([("A", 1), ("C", 2)], association.ChecklistItems.Select(i => (i.Text, i.Number)));
    }

    [Fact]
    public void RemoveChecklistItem_ItemOfOtherAssociation_False()
    {
        var item = TestData.Association().AddChecklistItem("A");

        Assert.False(TestData.Association().RemoveChecklistItem(item));
    }

    [Fact]
    public void MoveChecklistItem_LastToFirst_Renumbered()
    {
        var association = TestData.Association();
        association.AddChecklistItem("A");
        association.AddChecklistItem("B");
        var c = association.AddChecklistItem("C");

        association.MoveChecklistItem(c, 1);

        Assert.Equal([("C", 1), ("A", 2), ("B", 3)], association.ChecklistItems.Select(i => (i.Text, i.Number)));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(3)]
    public void MoveChecklistItem_NumberOutside_ThrowsArgumentOutOfRange(int number)
    {
        var association = TestData.Association();
        var a = association.AddChecklistItem("A");
        association.AddChecklistItem("B");

        Assert.Throws<ArgumentOutOfRangeException>(() => association.MoveChecklistItem(a, number));
    }
}
