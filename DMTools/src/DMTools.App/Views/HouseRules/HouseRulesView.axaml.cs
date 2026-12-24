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
        RuleList.DoubleTapped += (_, _) => Rules?.EditCommand.Execute(null);
        RuleList.KeyDown += (_, e) =>
        {
            switch (e.Key)
            {
                case Key.Enter:
                    Rules?.EditCommand.Execute(null);
                    break;
                case Key.Delete:
                    Rules?.DeleteCommand.Execute(null);
                    break;
            }
        };
    }

    private HouseRulesViewModel? Rules => DataContext as HouseRulesViewModel;
}
