using Avalonia.Controls;
using Avalonia.Interactivity;

namespace DMTools.App.Views.Feats;

/// <summary>The feat editor; the name is ready to be typed when it opens.</summary>
internal sealed partial class FeatEditorView : UserControl
{
    public FeatEditorView() => InitializeComponent();

    protected override void OnLoaded(RoutedEventArgs e)
    {
        base.OnLoaded(e);
        NameBox.Focus();
        NameBox.SelectAll();
    }
}
