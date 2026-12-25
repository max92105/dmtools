using System.ComponentModel;
using CommunityToolkit.Mvvm.ComponentModel;
using DMTools.Core.Classes;
using DMTools.Domain.Classes;

namespace DMTools.Presentation.Classes;

/// <summary>A column of a class table being edited: its name, its group, and a cell per level (always 20).</summary>
public sealed partial class TableColumn : ObservableObject
{
    public const string NoValue = "—";

    private TableColumn(string name, string group, IEnumerable<string> values)
    {
        Name = name;
        Group = group;
        Cells = [.. values.Select(value => new TableCell(value))];
        foreach (TableCell cell in Cells)
        {
            cell.PropertyChanged += OnCellChanged;
        }
    }

    /// <summary>A value changed.</summary>
    public event EventHandler? ValueChanged;

    [ObservableProperty]
    public partial string Name { get; set; }

    /// <summary>The common header of columns shown together (<see cref="ClassTableColumn.SpellSlotsGroup"/>); empty for most.</summary>
    public string Group { get; }

    public bool IsSpellSlot => Group == ClassTableColumn.SpellSlotsGroup;

    /// <summary>Levels 1 to 20.</summary>
    public IReadOnlyList<TableCell> Cells { get; }

    /// <summary>A column as stored (short value lists and nulls become empty cells).</summary>
    public static TableColumn From(ClassTableColumn column)
    {
        ArgumentNullException.ThrowIfNull(column);
        return new TableColumn(column.Name, column.Group,
            Enumerable.Range(1, ClassTableColumn.Levels).Select(level => ClassTableRows.ValueAt(column, level)));
    }

    /// <summary>A new column with "—" at every level.</summary>
    public static TableColumn New(string name, string group = "") =>
        new(name, group, Enumerable.Repeat(NoValue, ClassTableColumn.Levels));

    /// <summary>The column to store, its values trimmed when <paramref name="trim"/>.</summary>
    public ClassTableColumn ToColumn(bool trim) =>
        new() { Name = trim ? Name.Trim() : Name, Group = Group, Values = [.. Cells.Select(cell => trim ? cell.Value.Trim() : cell.Value)] };

    private void OnCellChanged(object? sender, PropertyChangedEventArgs e) => ValueChanged?.Invoke(this, EventArgs.Empty);
}
