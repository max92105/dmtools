using Avalonia.Controls;
using DMTools.App.Controls;
using DMTools.Presentation.Races;

namespace DMTools.App.Views.Races;

/// <summary>The races and their traits; a double click or Enter edits the selected race or trait, the Delete key deletes it.</summary>
internal sealed partial class RacesView : UserControl
{
    public RacesView()
    {
        InitializeComponent();
        ListKeys.Attach(RaceList, () => Races?.EditRaceCommand, () => Races?.DeleteRaceCommand);
        ListKeys.Attach(TraitList, () => Races?.EditTraitCommand, () => Races?.DeleteTraitCommand);
    }

    private RacesViewModel? Races => DataContext as RacesViewModel;
}
