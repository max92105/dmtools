using Avalonia.Controls;
using Avalonia.Interactivity;
using DMTools.Presentation.Classes;

namespace DMTools.App.Views.Classes;

/// <summary>The class and subclass editor; the name is ready to be typed when it opens.</summary>
internal sealed partial class ClassEditorView : UserControl
{
    public ClassEditorView()
    {
        InitializeComponent();
        // The features are put in level order once the level is typed, not at each key.
        LevelBox.LostFocus += (_, _) => (DataContext as ClassEditorViewModel)?.SortFeaturesCommand.Execute(null);
    }

    protected override void OnLoaded(RoutedEventArgs e)
    {
        base.OnLoaded(e);
        NameBox.Focus();
        NameBox.SelectAll();
    }
}
