using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using DMTools.Core.Classes;
using DMTools.Presentation.Classes;

namespace DMTools.App.Controls;

/// <summary>A class table on the Classes page: Level, Proficiency Bonus, Features, then the class's columns; plain text.</summary>
internal sealed class ClassTableGrid : Border
{
    public static readonly StyledProperty<DetailTable?> TableProperty = AvaloniaProperty.Register<ClassTableGrid, DetailTable?>(nameof(Table));

    /// <summary>The Features column wraps beyond this width.</summary>
    private const double FeaturesWidth = 260;

    private const int FeaturesColumn = 2;

    public ClassTableGrid() => HorizontalAlignment = HorizontalAlignment.Left;

    public DetailTable? Table
    {
        get => GetValue(TableProperty);
        set => SetValue(TableProperty, value);
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == TableProperty)
        {
            Child = Table is null ? null : Build(Table);
        }
    }

    private static Grid Build(DetailTable table)
    {
        Grid grid = TableCells.Grid(table.Headers.Count, table.Rows.Count + 1);
        for (int column = 0; column < table.Headers.Count; column++)
        {
            string group = column < table.Groups.Count ? table.Groups[column] : "";
            TableCells.AddHeader(grid, column, table.Headers[column], group.Length > 0 ? group : null);
        }

        for (int index = 0; index < table.Rows.Count; index++)
        {
            ClassTableRow row = table.Rows[index];
            string[] cells = [row.Level, row.ProficiencyBonus, row.Features, .. row.Values];
            for (int column = 0; column < cells.Length; column++)
            {
                TableCells.Add(grid, index + 1, column, TableCells.Text(cells[column], column == FeaturesColumn ? FeaturesWidth : null));
            }
        }

        return grid;
    }
}
