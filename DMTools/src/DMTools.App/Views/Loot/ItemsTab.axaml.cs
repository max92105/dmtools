using Avalonia.Controls;
using DMTools.Presentation.Loot;

namespace DMTools.App.Views.Loot;

/// <summary>The item library of the Loot Generator; a double click adds the item to the table chosen under the details.</summary>
internal sealed partial class ItemsTab : UserControl
{
    public ItemsTab()
    {
        InitializeComponent();
        ItemListBox.DoubleTapped += (_, _) =>
        {
            if (DataContext is LootGeneratorViewModel page && page.AddToTableCommand.CanExecute(null))
            {
                page.AddToTableCommand.Execute(null);
            }
        };
    }
}
