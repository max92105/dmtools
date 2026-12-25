using Avalonia.Controls;
using Avalonia.Data;
using Avalonia.Input;
using Avalonia.Interactivity;
using DMTools.Presentation.Loot;

namespace DMTools.App.Views.Loot;

/// <summary>
/// The loot tables. The name box renames on Enter or when it is left; a line's weight or quantity is committed on Enter
/// or when its box is left; a new table's name is selected, ready to be typed.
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
        if (e.Key == Key.Enter && e.Source is TextBox { Classes: var classes } box && classes.Contains("lineField"))
        {
            BindingOperations.GetBindingExpressionBase(box, TextBox.TextProperty)?.UpdateSource();
            e.Handled = true;
        }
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
