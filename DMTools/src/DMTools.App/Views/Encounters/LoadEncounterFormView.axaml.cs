using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using DMTools.App.Controls;
using DMTools.App.Dialogs;

namespace DMTools.App.Views.Encounters;

/// <summary>The Load Encounter dialog's form; the search has the focus, and a double click on an encounter loads it.</summary>
internal sealed partial class LoadEncounterFormView : UserControl
{
    public LoadEncounterFormView()
    {
        InitializeComponent();
        EncounterList.DoubleTapped += OnEncounterDoubleTapped;
    }

    protected override void OnLoaded(RoutedEventArgs e)
    {
        base.OnLoaded(e);
        SearchBox.Focus();
    }

    private void OnEncounterDoubleTapped(object? sender, TappedEventArgs e)
    {
        if (ListKeys.IsOnAnEntry(e.Source) && TopLevel.GetTopLevel(this) is FormDialogWindow dialog)
        {
            dialog.Accept();
        }
    }
}
