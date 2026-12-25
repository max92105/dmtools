using Avalonia.Controls;
using DMTools.App.Views.Books;
using DMTools.Presentation.Books;
using DMTools.Presentation.Dialogs;

namespace DMTools.App.Dialogs;

/// <summary>
/// A form in its own window (nothing may be drawn over the web view of a page), with the form's accepting button and
/// Cancel. Every form is listed here, so a missing view is found by a test, not by a user.
/// </summary>
internal sealed partial class FormDialogWindow : Window
{
    private static readonly Dictionary<Type, Func<Control>> Views = new()
    {
        [typeof(BookExportForm)] = () => new BookExportFormView(),
    };

    public FormDialogWindow()
    {
        InitializeComponent();
        AcceptButton.Click += (_, _) => Close(true);
        CancelButton.Click += (_, _) => Close(false);
    }

    /// <summary>The forms that have a view.</summary>
    public static IReadOnlyCollection<Type> FormTypes => Views.Keys;

    /// <summary>Shows the form over <paramref name="owner"/> until it is accepted or cancelled.</summary>
    /// <returns>Whether it was accepted.</returns>
    public static async Task<bool> ShowAsync(Window owner, IDialogForm form)
    {
        var dialog = new FormDialogWindow { DataContext = form };
        dialog.FormContent.Content = Views.TryGetValue(form.GetType(), out Func<Control>? create)
            ? create()
            : new TextBlock { Text = "No view for " + form.GetType().Name };
        return await dialog.ShowDialog<bool?>(owner) == true;
    }
}
