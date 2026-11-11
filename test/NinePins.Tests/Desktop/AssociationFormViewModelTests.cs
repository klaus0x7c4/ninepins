using NinePins.Contracts;
using NinePins.Desktop.ViewModels;

namespace NinePins.Tests.Desktop;

public class AssociationFormViewModelTests
{
    [Fact]
    public void ApplyTo_NewChecklistItem_RowGetsIdOnlyWhenAccepted()
    {
        // the save may still fail after ApplyTo (rollback), then the item does not exist
        var association = new Association("Testkegelverband");
        var form = new AssociationFormViewModel();
        form.Load(association);
        form.AddChecklistItemCommand.Execute(null);
        var row = form.Checklist[^1];
        row.Text = "Protest";

        form.ApplyTo(association);

        Assert.Null(row.Id);
        Assert.True(form.HasChanges);

        form.AcceptChanges();

        Assert.Equal(association.ChecklistItems.Single(item => item.Text == "Protest").Id, row.Id);
        Assert.False(form.HasChanges);
    }
}
