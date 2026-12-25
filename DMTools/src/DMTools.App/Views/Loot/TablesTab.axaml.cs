using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using DMTools.Presentation.Loot;

namespace DMTools.App.Views.Loot;

/// <summary>
/// The loot tables. The name box renames on Enter or when it is left; a line's weight or quantity is committed on Enter
/// or when its box is left, and the box then shows the value kept; a new table's name is selected, ready to be typed.
/// </summary>
internal sealed partial class TablesTab : UserControl
{
    private LootTablesPanel? _panel;

    public TablesTab()
    {
        InitializeComponent();
        TableNameBox.LostFocus += (_, _) => Rename();
        TableNameBox.KeyDown += (_, e) =>
        {
            if (e.Key == Key.Enter)
            {
                Rename();
            }
        };
        LineList.AddHandler(KeyDownEvent, CommitOnEnter, RoutingStrategies.Tunnel);
        LineList.AddHandler(LostFocusEvent, (_, e) => Commit(e.Source as TextBox), RoutingStrategies.Bubble);
    }

    protected override void OnDataContextChanged(EventArgs e)
    {
        base.OnDataContextChanged(e);
        _panel?.NameReadyToType -= OnNameReadyToType;
        _panel = (DataContext as LootGeneratorViewModel)?.TablesPanel;
        _panel?.NameReadyToType += OnNameReadyToType;
    }

    private static void CommitOnEnter(object? sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter && Commit(e.Source as TextBox))
        {
            e.Handled = true;
        }
    }

    /// <summary>Gives a line's box text to its row, then shows what the row kept (a weight that was not a number put back).</summary>
    private static bool Commit(TextBox? box)
    {
        if (box is not { DataContext: TableLineRow row } || !box.Classes.Contains("lineField"))
        {
            return false;
        }

        if (Equals(box.Tag, "weight"))
        {
            row.CommitWeight(box.Text ?? "");
            box.Text = row.WeightText;
        }
        else
        {
            row.CommitQuantity(box.Text ?? "");
            box.Text = row.QuantityText;
        }

        return true;
    }

    private void Rename()
    {
        if (_panel?.RenameTableCommand.CanExecute(null) == true)
        {
            _panel.RenameTableCommand.Execute(null);
        }
    }

    private void OnNameReadyToType(object? sender, EventArgs e)
    {
        TableNameBox.Focus();
        TableNameBox.SelectAll();
    }
}
