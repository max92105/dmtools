using Avalonia.Controls;
using Avalonia.Interactivity;

namespace DMTools.App.Views.Books;

/// <summary>The export dialog's form; the title is selected when it opens, to be typed over.</summary>
internal sealed partial class BookExportFormView : UserControl
{
    public BookExportFormView() => InitializeComponent();

    protected override void OnLoaded(RoutedEventArgs e)
    {
        base.OnLoaded(e);
        TitleBox.Focus();
        TitleBox.SelectAll();
    }
}
