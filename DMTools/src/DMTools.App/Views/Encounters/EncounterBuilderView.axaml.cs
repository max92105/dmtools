using Avalonia.Controls;
using DMTools.App.Controls;
using DMTools.Presentation.Encounters;

namespace DMTools.App.Views.Encounters;

/// <summary>
/// The Encounter Builder; a double click or Enter on a monster adds it as Add does, on a saved encounter loads it, and the
/// Delete key deletes the saved encounter chosen.
/// </summary>
internal sealed partial class EncounterBuilderView : UserControl
{
    public EncounterBuilderView()
    {
        InitializeComponent();
        ListKeys.Attach(MonsterList, () => Page?.AddCommand, () => null);
        ListKeys.Attach(SavedList, () => Page?.LoadCommand, () => Page?.DeleteCommand);
    }

    private EncounterBuilderViewModel? Page => DataContext as EncounterBuilderViewModel;
}
