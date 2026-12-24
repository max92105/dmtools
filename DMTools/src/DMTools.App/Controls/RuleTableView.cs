using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using DMTools.Core.HouseRules;

namespace DMTools.App.Controls;

/// <summary>
/// A table of a house rule, as DM Tools 1.x shows it: the header row, then rows of selectable text with every other
/// one shaded; short rows are filled with empty cells; a long cell wraps (Theme/Styles.axaml, "rule" classes).
/// </summary>
internal sealed class RuleTableView : Border
{
    public static readonly StyledProperty<RuleTable?> TableProperty = AvaloniaProperty.Register<RuleTableView, RuleTable?>(nameof(Table));

    public RuleTableView()
    {
        Classes.Add("ruleTable");
        HorizontalAlignment = HorizontalAlignment.Left;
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

    private static Grid BuildGrid(RuleTable table)
    {
        int columnCount = table.ColumnCount;
        var grid = new Grid();
        for (int column = 0; column < columnCount; column++)
        {
            grid.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Auto));
        }

        for (int row = 0; row < table.Rows.Count; row++)
        {
            grid.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
            IReadOnlyList<string> cells = table.Rows[row].Cells;
            for (int column = 0; column < columnCount; column++)
            {
                Border cell = Cell(column < cells.Count ? cells[column] : "", row, isLastColumn: column == columnCount - 1);
                Grid.SetRow(cell, row);
                Grid.SetColumn(cell, column);
                grid.Children.Add(cell);
            }
        }

        return grid;
    }

    private static Border Cell(string text, int row, bool isLastColumn)
    {
        bool isHeader = row == 0;
        var content = new SelectableTextBlock { Text = text };
        content.Classes.Add(isHeader ? "ruleHeaderText" : "ruleCellText");
        var cell = new Border { Child = content, BorderThickness = new Thickness(0, 0, isLastColumn ? 0 : 1, 1) };
        cell.Classes.Add("ruleCell");
        if (isHeader)
        {
            cell.Classes.Add("ruleHeaderCell");
        }
        else if (row % 2 == 0)
        {
            cell.Classes.Add("ruleShadedCell");
        }

        return cell;
    }
}
