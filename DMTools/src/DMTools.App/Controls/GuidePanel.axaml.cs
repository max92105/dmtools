using Avalonia;
using Avalonia.Controls;

namespace DMTools.App.Controls;

/// <summary>The guide of an editor: how to write the entry so it prints properly.</summary>
internal sealed partial class GuidePanel : UserControl
{
    public static readonly StyledProperty<string> TitleProperty = AvaloniaProperty.Register<GuidePanel, string>(nameof(Title), "");

    public static readonly StyledProperty<IReadOnlyList<string>> LinesProperty =
        AvaloniaProperty.Register<GuidePanel, IReadOnlyList<string>>(nameof(Lines), []);

    public GuidePanel() => InitializeComponent();

    /// <summary>"HOW TO WRITE A FEAT".</summary>
    public string Title
    {
        get => GetValue(TitleProperty);
        set => SetValue(TitleProperty, value);
    }

    public IReadOnlyList<string> Lines
    {
        get => GetValue(LinesProperty);
        set => SetValue(LinesProperty, value);
    }
}
