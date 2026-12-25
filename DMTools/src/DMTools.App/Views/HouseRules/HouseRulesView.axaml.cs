using Avalonia.Controls;
using DMTools.App.Controls;
using DMTools.Presentation.HouseRules;

namespace DMTools.App.Views.HouseRules;

/// <summary>The house rules; a double click or Enter on a rule edits it, the Delete key deletes it.</summary>
internal sealed partial class HouseRulesView : UserControl
{
    public HouseRulesView()
    {
        InitializeComponent();
        ListKeys.Attach(RuleList, () => Rules?.EditCommand, () => Rules?.DeleteCommand);
    }

    private HouseRulesViewModel? Rules => DataContext as HouseRulesViewModel;
}
