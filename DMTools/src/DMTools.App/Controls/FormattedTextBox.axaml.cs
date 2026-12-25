using Avalonia;
using Avalonia.Controls;

namespace DMTools.App.Controls;

/// <summary>A long text of an exportable entry with its formatting buttons (its data context is a FormattedText).</summary>
internal sealed partial class FormattedTextBox : UserControl
{
    public static readonly StyledProperty<string> LabelProperty = AvaloniaProperty.Register<FormattedTextBox, string>(nameof(Label), "");

    public static readonly StyledProperty<bool> ShowsLayoutButtonsProperty =
        AvaloniaProperty.Register<FormattedTextBox, bool>(nameof(ShowsLayoutButtons), defaultValue: true);

    public FormattedTextBox() => InitializeComponent();

    /// <summary>"DESCRIPTION", over the box.</summary>
    public string Label
    {
        get => GetValue(LabelProperty);
        set => SetValue(LabelProperty, value);
    }

    /// <summary>Bullets, options, tables and notes: not for a text printed in one table cell (a trait's effect).</summary>
    public bool ShowsLayoutButtons
    {
        get => GetValue(ShowsLayoutButtonsProperty);
        set => SetValue(ShowsLayoutButtonsProperty, value);
    }

    /// <summary>The text box (tests select in it).</summary>
    public TextBox TextBox => Box;
}
