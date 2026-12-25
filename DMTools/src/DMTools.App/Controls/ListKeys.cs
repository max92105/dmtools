using System.Windows.Input;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.VisualTree;

namespace DMTools.App.Controls;

/// <summary>
/// The keys and clicks of a list page's list: a double click or Enter opens the selected entry, the Delete key deletes
/// it, as the page's buttons do (only when their command may run).
/// </summary>
internal static class ListKeys
{
    /// <param name="list">The list.</param>
    /// <param name="open">The page's command that opens the selected entry (read each time: the page can change).</param>
    /// <param name="delete">The page's command that deletes it.</param>
    public static void Attach(ListBox list, Func<ICommand?> open, Func<ICommand?> delete)
    {
        list.DoubleTapped += (_, e) =>
        {
            if (IsOnAnEntry(e.Source))
            {
                Run(open());
            }
        };
        list.KeyDown += (_, e) => e.Handled = !IsInABox(e.Source) && e.Key switch
        {
            Key.Enter => Run(open()),
            Key.Delete => Run(delete()),
            _ => false,
        };
    }

    /// <summary>A double click on an entry's text, not on its tick box or buttons, nor on the scroll bar or empty space.</summary>
    public static bool IsOnAnEntry(object? source) =>
        source is Visual visual
        && visual.FindAncestorOfType<ListBoxItem>(includeSelf: true) is not null
        && visual.FindAncestorOfType<ToggleButton>(includeSelf: true) is null
        && visual.FindAncestorOfType<Button>(includeSelf: true) is null;

    /// <summary>A key typed in a box of an entry (a player's initiative): Enter and Delete are the box's, not the list's.</summary>
    private static bool IsInABox(object? source) =>
        source is Visual visual
        && (visual.FindAncestorOfType<TextBox>(includeSelf: true) is not null || visual.FindAncestorOfType<NumericUpDown>(includeSelf: true) is not null);

    private static bool Run(ICommand? command)
    {
        if (command?.CanExecute(null) != true)
        {
            return false;
        }

        command.Execute(null);
        return true;
    }
}
