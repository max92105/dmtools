using Avalonia.Controls;
using Avalonia.Media;

namespace DMTools.App.Controls;

/// <summary>The cells of the class tables, written once: a grid of auto-sized columns, header and body cells (theme "table" classes).</summary>
internal static class TableCells
{
    /// <summary>A grid of <paramref name="columns"/> auto-sized columns and <paramref name="rows"/> auto-sized rows.</summary>
    public static Grid Grid(int columns, int rows)
    {
        var grid = new Grid();
        for (int column = 0; column < columns; column++)
        {
            grid.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Auto));
        }

        for (int row = 0; row < rows; row++)
        {
            grid.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
        }

        return grid;
    }

    public static void AddHeader(Grid grid, int column, string text, string? tip = null)
    {
        var content = new TextBlock { Text = text };
        content.Classes.Add("tableHeaderText");
        Border cell = Cell(content);
        cell.Classes.Add("tableHeaderCell");
        if (tip is not null)
        {
            ToolTip.SetTip(cell, tip);
        }

        Place(grid, cell, 0, column);
    }

    /// <summary>A body cell; every other row is shaded.</summary>
    public static void Add(Grid grid, int row, int column, Control content)
    {
        Border cell = Cell(content);
        if (row % 2 == 0)
        {
            cell.Classes.Add("tableShadedCell");
        }

        Place(grid, cell, row, column);
    }

    public static TextBlock Text(string text, double? maxWidth = null)
    {
        var content = new TextBlock { Text = text, TextWrapping = TextWrapping.Wrap };
        content.Classes.Add("tableCellText");
        if (maxWidth is { } width)
        {
            content.MaxWidth = width;
        }

        return content;
    }

    private static Border Cell(Control content)
    {
        var cell = new Border { Child = content };
        cell.Classes.Add("tableCell");
        return cell;
    }

    private static void Place(Grid grid, Control cell, int row, int column)
    {
        Avalonia.Controls.Grid.SetRow(cell, row);
        Avalonia.Controls.Grid.SetColumn(cell, column);
        grid.Children.Add(cell);
    }
}
