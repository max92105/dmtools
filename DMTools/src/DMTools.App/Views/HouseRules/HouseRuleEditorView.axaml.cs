using Avalonia;
using Avalonia.Controls;

namespace DMTools.App.Views.HouseRules;

/// <summary>The house rule editor; it opens with the title selected, ready to type.</summary>
internal sealed partial class HouseRuleEditorView : UserControl
{
    public HouseRuleEditorView() => InitializeComponent();

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        TitleBox.Focus();
        TitleBox.SelectAll();
    }
}
