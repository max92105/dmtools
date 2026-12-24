using Avalonia.Controls;

namespace DMTools.App.Dialogs;

/// <summary>
/// A message with buttons, in its own window (nothing may be drawn over the web view of a page). Returns the index of
/// the button pressed.
/// </summary>
internal sealed partial class DialogWindow : Window
{
    public DialogWindow() => InitializeComponent();

    /// <summary>Shows the dialog over <paramref name="owner"/> until a button is pressed.</summary>
    /// <returns>The index of the button pressed; the cancel button's when the dialog is closed another way.</returns>
    public static async Task<int> AskAsync(Window owner, string title, string message, IReadOnlyList<DialogButton> buttons)
    {
        DialogWindow dialog = Build(title, message, buttons);
        int? pressed = await dialog.ShowDialog<int?>(owner);
        return pressed ?? CancelIndex(buttons);
    }

    /// <summary>The window shown instead of the main window when DM Tools could not start.</summary>
    /// <param name="error">What went wrong.</param>
    /// <param name="logFolder">Where the log is; null when DM Tools could not even find its folder.</param>
    public static DialogWindow ForStartupError(string error, string? logFolder) =>
        ForMessageAtStart("DM Tools could not start:\n" + error + (logFolder is null ? "" : "\n\nThe log has the details, in " + logFolder));

    /// <summary>A message shown instead of the main window (DM Tools does not start), closed by its one button.</summary>
    public static DialogWindow ForMessageAtStart(string message)
    {
        DialogWindow dialog = Build("DM Tools", message, [new DialogButton("Close", DialogButton.Amber, IsDefault: true, IsCancel: true)]);
        dialog.WindowStartupLocation = WindowStartupLocation.CenterScreen;
        dialog.ShowInTaskbar = true;
        return dialog;
    }

    private static DialogWindow Build(string title, string message, IReadOnlyList<DialogButton> buttons)
    {
        var dialog = new DialogWindow { Title = title };
        dialog.MessageText.Text = message;
        for (int index = 0; index < buttons.Count; index++)
        {
            dialog.ButtonsPanel.Children.Add(dialog.CreateButton(buttons[index], index));
        }

        return dialog;
    }

    private static int CancelIndex(IReadOnlyList<DialogButton> buttons)
    {
        for (int index = 0; index < buttons.Count; index++)
        {
            if (buttons[index].IsCancel)
            {
                return index;
            }
        }

        return buttons.Count - 1;
    }

    private Button CreateButton(DialogButton button, int index)
    {
        var control = new Button { Content = button.Text, IsDefault = button.IsDefault, IsCancel = button.IsCancel };
        control.Classes.Add(button.StyleClass);
        control.Click += (_, _) => Close(index);
        return control;
    }
}
