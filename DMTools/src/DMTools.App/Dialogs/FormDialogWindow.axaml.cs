using Avalonia;
using Avalonia.Controls;
using DMTools.App.Views.Books;
using DMTools.App.Views.Characters;
using DMTools.App.Views.Combat;
using DMTools.App.Views.Encounters;
using DMTools.App.Views.Monsters;
using DMTools.Domain.Monsters;
using DMTools.Presentation.Books;
using DMTools.Presentation.Characters;
using DMTools.Presentation.Combat;
using DMTools.Presentation.Dialogs;
using DMTools.Presentation.Encounters;
using DMTools.Presentation.Monsters.Library;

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
        [typeof(PartLibraryForm<MonsterAction>)] = () => new PartLibraryFormView(),
        [typeof(PartLibraryForm<MonsterTrait>)] = () => new PartLibraryFormView(),
        [typeof(PcEditorForm)] = () => new PcEditorFormView(),
        [typeof(ConditionsForm)] = () => new ConditionsFormView(),
        [typeof(LoadEncounterForm)] = () => new LoadEncounterFormView(),
    };

    public FormDialogWindow()
    {
        InitializeComponent();
        AcceptButton.Click += (_, _) => Accept();
        CancelButton.Click += (_, _) => Close(false);
    }

    /// <summary>Closes the dialog as accepted, when the form may be (a double click on a list's choice).</summary>
    public void Accept()
    {
        if (DataContext is IDialogForm { CanAccept: true })
        {
            Close(true);
        }
    }

    /// <summary>The forms that have a view.</summary>
    public static IReadOnlyCollection<Type> FormTypes => Views.Keys;

    /// <summary>Shows the form over <paramref name="owner"/> until it is accepted or cancelled.</summary>
    /// <returns>Whether it was accepted.</returns>
    public static async Task<bool> ShowAsync(Window owner, IDialogForm form)
    {
        var dialog = new FormDialogWindow { DataContext = form };
        if (form is ISizedDialogForm sized)
        {
            dialog.SizeToContent = SizeToContent.Manual;
            dialog.CanResize = true;
            // Never larger than the screen (a small laptop at 125 %): its buttons stay in view.
            Size room = owner.Screens.ScreenFromWindow(owner) is { } screen
                ? screen.WorkingArea.Size.ToSize(screen.Scaling) * 0.92
                : new Size(sized.Width, sized.Height);
            dialog.Width = Math.Min(sized.Width, room.Width);
            dialog.Height = Math.Min(sized.Height, room.Height);
        }

        dialog.FormContent.Content = Views.TryGetValue(form.GetType(), out Func<Control>? create)
            ? create()
            : new TextBlock { Text = "No view for " + form.GetType().Name };
        return await dialog.ShowDialog<bool?>(owner) == true;
    }
}
