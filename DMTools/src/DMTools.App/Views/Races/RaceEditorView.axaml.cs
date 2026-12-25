using Avalonia.Controls;
using Avalonia.Interactivity;

namespace DMTools.App.Views.Races;

/// <summary>The race editor; the name is ready to be typed when it opens.</summary>
internal sealed partial class RaceEditorView : UserControl
{
    public RaceEditorView() => InitializeComponent();

    protected override void OnLoaded(RoutedEventArgs e)
    {
        base.OnLoaded(e);
        NameBox.Focus();
        NameBox.SelectAll();
    }
}
