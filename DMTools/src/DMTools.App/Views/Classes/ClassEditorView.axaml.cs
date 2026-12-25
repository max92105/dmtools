using Avalonia.Controls;
using Avalonia.Interactivity;

namespace DMTools.App.Views.Classes;

/// <summary>The class and subclass editor; the name is ready to be typed when it opens.</summary>
internal sealed partial class ClassEditorView : UserControl
{
    public ClassEditorView() => InitializeComponent();

    protected override void OnLoaded(RoutedEventArgs e)
    {
        base.OnLoaded(e);
        NameBox.Focus();
        NameBox.SelectAll();
    }
}
