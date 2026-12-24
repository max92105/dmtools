using Avalonia.Controls;
using Avalonia.Input;
using DMTools.Presentation.Monsters;

namespace DMTools.App.Views.Monsters;

/// <summary>The monster list; a double click or Enter on a monster opens it, like its Edit button.</summary>
internal sealed partial class MonsterListView : UserControl
{
    public MonsterListView()
    {
        InitializeComponent();
        MonsterList.DoubleTapped += (_, _) => OpenSelected();
        MonsterList.KeyDown += (_, e) =>
        {
            if (e.Key == Key.Enter)
            {
                OpenSelected();
            }
        };
    }

    private void OpenSelected()
    {
        if (DataContext is MonsterListViewModel list && MonsterList.SelectedItem is MonsterListItem monster)
        {
            list.OpenCommand.Execute(monster);
        }
    }
}
