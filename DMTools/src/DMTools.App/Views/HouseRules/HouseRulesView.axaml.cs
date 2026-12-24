using Avalonia.Controls;
using Avalonia.Input;
using DMTools.Presentation.HouseRules;

namespace DMTools.App.Views.HouseRules;

/// <summary>The house rules; a double click or Enter on a rule edits it, the Delete key deletes it.</summary>
internal sealed partial class HouseRulesView : UserControl
{
    public HouseRulesView()
    {
        InitializeComponent();
        RuleList.DoubleTapped += (_, _) => Run(Rules?.EditCommand);
        RuleList.KeyDown += (_, e) => e.Handled = e.Key switch
        {
            Key.Enter => Run(Rules?.EditCommand),
            Key.Delete => Run(Rules?.DeleteCommand),
            _ => false,
        };
    }

    private HouseRulesViewModel? Rules => DataContext as HouseRulesViewModel;

    // As the buttons do: only when the command may run (a rule is selected, nothing is running yet).
    private static bool Run(System.Windows.Input.ICommand? command)
    {
        if (command?.CanExecute(null) != true)
        {
            return false;
        }

        command.Execute(null);
        return true;
    }
}
