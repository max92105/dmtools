using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using DMTools.Presentation.Editing;

namespace DMTools.App.Controls;

/// <summary>
/// A long text of an exportable entry with its formatting buttons (its data context is a FormattedText). The buttons'
/// keys work only while the box has the focus, and only for the buttons shown.
/// </summary>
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

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == DataContextProperty || change.Property == ShowsLayoutButtonsProperty)
        {
            BindKeys();
        }
    }

    private static KeyGesture Gesture(Key key, KeyModifiers modifiers = KeyModifiers.None) =>
        new(key, (OperatingSystem.IsMacOS() ? KeyModifiers.Meta : KeyModifiers.Control) | modifiers);

    // On the box, not on the buttons: a button's key would also run while another field has the focus, or while hidden.
    private void BindKeys()
    {
        Box.KeyBindings.Clear();
        if (DataContext is not FormattedText text)
        {
            return;
        }

        Box.KeyBindings.Add(new KeyBinding { Gesture = Gesture(Key.I), Command = text.ItalicizeCommand });
        if (ShowsLayoutButtons)
        {
            Box.KeyBindings.Add(new KeyBinding { Gesture = Gesture(Key.B), Command = text.ToggleBulletsCommand });
            Box.KeyBindings.Add(new KeyBinding { Gesture = Gesture(Key.O, KeyModifiers.Shift), Command = text.InsertOptionsCommand });
            Box.KeyBindings.Add(new KeyBinding { Gesture = Gesture(Key.T, KeyModifiers.Shift), Command = text.InsertTableCommand });
            Box.KeyBindings.Add(new KeyBinding { Gesture = Gesture(Key.N, KeyModifiers.Shift), Command = text.AddNoteCommand });
        }
    }
}
