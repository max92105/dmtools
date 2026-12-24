namespace DMTools.App.Dialogs;

/// <summary>A button of a <see cref="DialogWindow"/>.</summary>
/// <param name="Text">What it says.</param>
/// <param name="StyleClass">Its style: <see cref="Amber"/>, <see cref="Ghost"/> or <see cref="Danger"/> (Theme/Styles.axaml).</param>
/// <param name="IsDefault">Pressed by Enter.</param>
/// <param name="IsCancel">Pressed by Esc, and the answer when the dialog is closed another way.</param>
internal sealed record DialogButton(string Text, string StyleClass, bool IsDefault = false, bool IsCancel = false)
{
    public const string Amber = "amber";
    public const string Ghost = "ghost";
    public const string Danger = "danger";
}
