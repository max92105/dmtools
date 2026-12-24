using Avalonia;
using Avalonia.Controls;
using DMTools.Core.HouseRules;

namespace DMTools.App.Controls;

/// <summary>Shows the blocks of a house rule (<see cref="RuleText.Parse"/>): headings, paragraphs and tables.</summary>
internal sealed partial class RuleTextView : UserControl
{
    public static readonly StyledProperty<IReadOnlyList<RuleBlock>?> BlocksProperty =
        AvaloniaProperty.Register<RuleTextView, IReadOnlyList<RuleBlock>?>(nameof(Blocks));

    public RuleTextView() => InitializeComponent();

    public IReadOnlyList<RuleBlock>? Blocks
    {
        get => GetValue(BlocksProperty);
        set => SetValue(BlocksProperty, value);
    }
}
