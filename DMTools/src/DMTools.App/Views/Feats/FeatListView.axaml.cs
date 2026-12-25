using Avalonia.Controls;
using DMTools.App.Controls;
using DMTools.Presentation.Feats;

namespace DMTools.App.Views.Feats;

/// <summary>The feats; a double click or Enter on a feat edits it, the Delete key deletes it.</summary>
internal sealed partial class FeatListView : UserControl
{
    public FeatListView()
    {
        InitializeComponent();
        ListKeys.Attach(FeatList, () => Feats?.EditCommand, () => Feats?.DeleteCommand);
    }

    private FeatListViewModel? Feats => DataContext as FeatListViewModel;
}
