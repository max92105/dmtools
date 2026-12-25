using Avalonia.Controls;

namespace DMTools.App.Views.Loot;

/// <summary>The treasure of the Loot Generator and its roll log, which shows its last lines.</summary>
internal sealed partial class TreasureTab : UserControl
{
    public TreasureTab()
    {
        InitializeComponent();
        LogBox.PropertyChanged += (_, e) =>
        {
            if (e.Property == TextBox.TextProperty)
            {
                LogBox.CaretIndex = LogBox.Text?.Length ?? 0;
            }
        };
    }
}
