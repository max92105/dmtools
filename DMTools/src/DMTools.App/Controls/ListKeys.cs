using System.Windows.Input;
using Avalonia.Controls;
using Avalonia.Input;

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
        list.DoubleTapped += (_, _) => Run(open());
        list.KeyDown += (_, e) => e.Handled = e.Key switch
        {
            Key.Enter => Run(open()),
            Key.Delete => Run(delete()),
            _ => false,
        };
    }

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
