using Avalonia.Controls;
using DMTools.App.Controls;
using DMTools.Presentation.Characters;

namespace DMTools.App.Views.Characters;

/// <summary>The PC Manager; a double click or Enter on a character opens it, like its Edit button.</summary>
internal sealed partial class PcListView : UserControl
{
    public PcListView()
    {
        InitializeComponent();
        ListKeys.Attach(CharacterList, () => (DataContext as PcListViewModel)?.OpenCommand, () => (DataContext as PcListViewModel)?.DeleteCommand);
    }
}
