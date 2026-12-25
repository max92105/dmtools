using Avalonia.Controls;
using Avalonia.Interactivity;

namespace DMTools.App.Views.Races;

/// <summary>The trait editor; the name is ready to be typed when it opens.</summary>
internal sealed partial class RaceTraitEditorView : UserControl
{
    public RaceTraitEditorView() => InitializeComponent();

    protected override void OnLoaded(RoutedEventArgs e)
    {
        base.OnLoaded(e);
        NameBox.Focus();
        NameBox.SelectAll();
    }
}
