using Avalonia.Controls;
using Avalonia.Interactivity;

namespace DMTools.App.Views.Characters;

/// <summary>The player character dialog's form; the name is selected when it opens, to be typed over.</summary>
internal sealed partial class PcEditorFormView : UserControl
{
    public PcEditorFormView() => InitializeComponent();

    protected override void OnLoaded(RoutedEventArgs e)
    {
        base.OnLoaded(e);
        NameBox.Focus();
        NameBox.SelectAll();
    }
}
