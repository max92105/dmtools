using Avalonia.Controls;
using DMTools.App.Controls;
using DMTools.Presentation.Monsters;

namespace DMTools.App.Views.Monsters;

/// <summary>The Monster Manager; a double click or Enter on a monster opens it, like its Edit button.</summary>
internal sealed partial class MonsterListView : UserControl
{
    public MonsterListView()
    {
        InitializeComponent();
        ListKeys.Attach(MonsterList, () => (DataContext as MonsterListViewModel)?.OpenCommand, () => null);
        MonsterList.SelectionChanged += (_, _) =>
        {
            if (MonsterList.SelectedItem is { } chosen)
            {
                MonsterList.ScrollIntoView(chosen);
            }
        };
    }
}
