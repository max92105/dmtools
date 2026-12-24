using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using DMTools.Core.HouseRules;

namespace DMTools.App.Controls;

/// <summary>
/// A table of a house rule: the header row in amber capitals, rows of selectable text, short rows filled with empty
/// cells. A cell wraps past <see cref="CellMaxWidth"/>, so a long table stays within the page.
/// </summary>
internal sealed class RuleTableView : Border
{
    public static readonly StyledProperty<RuleTable?> TableProperty = AvaloniaProperty.Register<RuleTableView, RuleTable?>(nameof(Table));

    private const double CellMaxWidth = 300;

    public RuleTableView()
    {
        HorizontalAlignment = HorizontalAlignment.Left;
        BorderThickness = new Thickness(1);
        Margin = new Thickness(0, 6, 0, 10);
    }

    public RuleTable? Table
    {
        get => GetValue(TableProperty);
        set => SetValue(TableProperty, value);
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == TableProperty)
        {
            Child = Table is null ? null : BuildGrid(Table);
        }
    }

    private Grid BuildGrid(RuleTable table)
    {
        BorderBrush = Resource("AmberLineBrush");
        var grid = new Grid();
        for (int column = 0; column < table.ColumnCount; column++)
        {
            grid.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Auto));
        }

        for (int row = 0; row < table.Rows.Count; row++)
        {
            grid.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
            IReadOnlyList<string> cells = table.Rows[row].Cells;
            for (int column = 0; column < table.ColumnCount; column++)
            {
                Control cell = Cell(column < cells.Count ? cells[column] : "", isHeader: row == 0, isLastColumn: column == table.ColumnCount - 1);
                Grid.SetRow(cell, row);
                Grid.SetColumn(cell, column);
                grid.Children.Add(cell);
            }
        }

        return grid;
    }

    private Border Cell(string text, bool isHeader, bool isLastColumn) => new()
    {
        Background = isHeader ? Resource("PanelBrush") : null,
        BorderBrush = Resource("AmberHoverBrush"),
        BorderThickness = new Thickness(0, 0, isLastColumn ? 0 : 1, 1),
        Padding = new Thickness(12, 5),
        Child = new SelectableTextBlock
        {
            Text = isHeader ? text.ToUpperInvariant() : text,
            FontSize = isHeader ? 11 : 13,
            FontWeight = isHeader ? FontWeight.Bold : FontWeight.Normal,
            Foreground = Resource(isHeader ? "AmberSoftBrush" : "TextBrush"),
            TextWrapping = TextWrapping.Wrap,
            MaxWidth = CellMaxWidth,
        },
    };

    private IBrush? Resource(string key) => this.TryFindResource(key, out object? value) ? value as IBrush : null;
}
