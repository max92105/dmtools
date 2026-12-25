using Avalonia.Controls;
using Avalonia.Interactivity;

namespace DMTools.App.Views.Loot;

/// <summary>The item editor; the name is ready to be typed when it opens.</summary>
internal sealed partial class ItemEditorView : UserControl
{
    public ItemEditorView() => InitializeComponent();

    protected override void OnLoaded(RoutedEventArgs e)
    {
        base.OnLoaded(e);
        NameBox.Focus();
        NameBox.SelectAll();
    }
}
