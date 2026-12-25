using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using DMTools.App.Controls;
using DMTools.App.Dialogs;

namespace DMTools.App.Views.Monsters;

/// <summary>The library dialog's form; a double click on a line applies it.</summary>
internal sealed partial class PartLibraryFormView : UserControl
{
    public PartLibraryFormView()
    {
        InitializeComponent();
        PartList.DoubleTapped += OnPartDoubleTapped;
    }

    protected override void OnLoaded(RoutedEventArgs e)
    {
        base.OnLoaded(e);
        MonsterBox.Focus();
    }

    private void OnPartDoubleTapped(object? sender, TappedEventArgs e)
    {
        if (ListKeys.IsOnAnEntry(e.Source) && TopLevel.GetTopLevel(this) is FormDialogWindow dialog)
        {
            dialog.Accept();
        }
    }
}
