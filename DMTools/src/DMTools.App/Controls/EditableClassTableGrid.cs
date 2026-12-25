using System.Collections.Specialized;
using System.ComponentModel;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Threading;
using DMTools.Presentation.Classes;

namespace DMTools.App.Controls;

/// <summary>
/// The class table of the class editor: a row per level, a text box per value. Built again only when the columns change,
/// once for many changes (never on a value edit, so the focus stays); a value is written to its cell as it is typed. Enter, Up and Down move within a column; Tab moves along the row.
/// </summary>
internal sealed class EditableClassTableGrid : Border
{
    public static readonly StyledProperty<ClassTableEditor?> EditorProperty =
        AvaloniaProperty.Register<EditableClassTableGrid, ClassTableEditor?>(nameof(Editor));

    private TextBox[,] _boxes = new TextBox[0, 0];
    private bool _isRebuildPending;

    /// <summary>The columns whose renaming rebuilds the grid.</summary>
    private readonly HashSet<TableColumn> _watched = [];

    public EditableClassTableGrid() => HorizontalAlignment = HorizontalAlignment.Left;

    public ClassTableEditor? Editor
    {
        get => GetValue(EditorProperty);
        set => SetValue(EditorProperty, value);
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property != EditorProperty)
        {
            return;
        }

        if (change.OldValue is ClassTableEditor old)
        {
            old.Columns.CollectionChanged -= OnColumnsChanged;
            Watch([.. _watched], watch: false);
        }

        if (change.NewValue is ClassTableEditor editor)
        {
            editor.Columns.CollectionChanged += OnColumnsChanged;
            Watch(editor.Columns, watch: true);
        }

        RebuildSoon();
    }

    private void OnColumnsChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        // A reset (Clear) gives no old items: every column watched is let go, then the ones there now are watched again.
        if (e.Action == NotifyCollectionChangedAction.Reset && sender is IEnumerable<TableColumn> columns)
        {
            Watch([.. _watched], watch: false);
            Watch(columns, watch: true);
        }

        Watch(e.OldItems?.OfType<TableColumn>() ?? [], watch: false);
        Watch(e.NewItems?.OfType<TableColumn>() ?? [], watch: true);
        RebuildSoon();
    }

    private void Watch(IEnumerable<TableColumn> columns, bool watch)
    {
        foreach (TableColumn column in columns)
        {
            column.PropertyChanged -= OnColumnRenamed;
            _watched.Remove(column);
            if (watch)
            {
                column.PropertyChanged += OnColumnRenamed;
                _watched.Add(column);
            }
        }
    }

    private void OnColumnRenamed(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(TableColumn.Name))
        {
            RebuildSoon();
        }
    }

    // Once for many changes in a row (loading a class, adding the spell slots).
    private void RebuildSoon()
    {
        if (_isRebuildPending)
        {
            return;
        }

        _isRebuildPending = true;
        Dispatcher.UIThread.Post(() =>
        {
            _isRebuildPending = false;
            Rebuild();
        });
    }

    private void Rebuild()
    {
        if (Editor is not { } editor)
        {
            Child = null;
            return;
        }

        IReadOnlyList<string> levels = ClassTableEditor.LevelNames;
        List<TableColumn> columns = [.. editor.Columns];
        Grid grid = TableCells.Grid(columns.Count + 1, levels.Count + 1);
        TableCells.AddHeader(grid, 0, "Level");
        for (int column = 0; column < columns.Count; column++)
        {
            TableCells.AddHeader(grid, column + 1, columns[column].Name, columns[column].Group.Length > 0 ? columns[column].Group : null);
        }

        // Row by row: Tab goes along a row, as the children's order.
        _boxes = new TextBox[levels.Count, columns.Count];
        for (int level = 0; level < levels.Count; level++)
        {
            TableCells.Add(grid, level + 1, 0, TableCells.Text(levels[level]));
            for (int column = 0; column < columns.Count; column++)
            {
                TextBox box = Box(columns[column].Cells[level], level, column, columns[column].Name);
                _boxes[level, column] = box;
                TableCells.Add(grid, level + 1, column + 1, box);
            }
        }

        Child = grid;
    }

    private TextBox Box(TableCell cell, int level, int column, string columnName)
    {
        var box = new TextBox { Text = cell.Value };
        box.Classes.Add("tableCellBox");
        AutomationProperties.SetName(box, $"{columnName}, level {level + 1}");
        box.TextChanged += (_, _) => cell.Value = box.Text ?? "";
        box.KeyDown += (_, e) => e.Handled = e.Key switch
        {
            Key.Up => MoveTo(level - 1, column),
            Key.Down or Key.Enter => MoveTo(level + 1, column),
            _ => false,
        };
        return box;
    }

    private bool MoveTo(int level, int column)
    {
        if (level < 0 || level >= _boxes.GetLength(0))
        {
            return false;
        }

        TextBox box = _boxes[level, column];
        box.Focus();
        box.SelectAll();
        return true;
    }
}
