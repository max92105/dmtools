using System.Globalization;
using Avalonia.Controls;
using Avalonia.Input;
using DMTools.Domain;

namespace DMTools.App.Controls;

/// <summary>
/// A number box for whole numbers: "2.5" is refused, and a box left empty comes back to 0 (or its minimum) when it loses
/// the focus, so what it shows is always what is saved. Its limits are those of the numbers DM Tools keeps
/// (<see cref="WholeNumbers"/>) unless a view sets narrower ones.
/// </summary>
internal sealed class WholeNumberBox : NumericUpDown
{
    public WholeNumberBox()
    {
        FormatString = "0";
        ParsingNumberStyle = NumberStyles.Integer;
        Increment = 1;
        Minimum = WholeNumbers.Min;
        Maximum = WholeNumbers.Max;
    }

    // Styled as a NumericUpDown (Theme/Styles.axaml).
    protected override Type StyleKeyOverride => typeof(NumericUpDown);

    protected override void OnLostFocus(FocusChangedEventArgs e)
    {
        base.OnLostFocus(e);
        Value ??= Math.Max(Minimum, 0m);
    }
}
