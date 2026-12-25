using Avalonia.Controls;
using DMTools.App.Controls;
using DMTools.Presentation.Encounters;

namespace DMTools.App.Views.Encounters;

/// <summary>
/// The Encounter Builder; a double click or Enter on a saved encounter loads it, and the Delete key deletes the one chosen
/// (on a monster, the picker adds it).
/// </summary>
internal sealed partial class EncounterBuilderView : UserControl
{
    public EncounterBuilderView()
    {
        InitializeComponent();
        ListKeys.Attach(SavedList, () => Page?.LoadCommand, () => Page?.DeleteCommand);
    }

    private EncounterBuilderViewModel? Page => DataContext as EncounterBuilderViewModel;
}
