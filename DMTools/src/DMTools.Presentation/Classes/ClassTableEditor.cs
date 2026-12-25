using System.Collections.ObjectModel;
using System.Collections.Specialized;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using DMTools.Domain.Classes;
using DMTools.Domain.Rules;
using DMTools.Presentation.Dialogs;

namespace DMTools.Presentation.Classes;

/// <summary>
/// The class table of the class editor (or a subclass's extra columns): the columns, with a name box to add or rename one,
/// Remove, and "+ Spell slots" (the missing 1st to 9th level columns, kept last and in level order).
/// </summary>
public sealed partial class ClassTableEditor : ObservableObject
{
    private const string DialogTitle = "Class table";

    private readonly IDialogService _dialogs;

    /// <summary>Several columns change at once (loading, spell slots): one Changed at the end.</summary>
    private bool _isChangingMany;

    public ClassTableEditor(IDialogService dialogs)
    {
        _dialogs = dialogs;
        ColumnName = "";
        Columns.CollectionChanged += OnColumnsChanged;
    }

    /// <summary>The columns or a value changed.</summary>
    public event EventHandler? Changed;

    /// <summary>The spell slot levels, in order: the names of the spell slot columns.</summary>
    public static IReadOnlyList<string> SpellSlotLevels { get; } = [.. Enumerable.Range(1, 9).Select(Ordinal.Of)];

    /// <summary>"1st" to "20th": the rows.</summary>
    public static IReadOnlyList<string> LevelNames { get; } = [.. Enumerable.Range(1, ClassTableColumn.Levels).Select(Ordinal.Of)];

    public ObservableCollection<TableColumn> Columns { get; } = [];

    /// <summary>The column to rename or remove.</summary>
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(RenameColumnCommand), nameof(RemoveColumnCommand))]
    public partial TableColumn? SelectedColumn { get; set; }

    /// <summary>The name of a new column, or the new name of the selected one.</summary>
    [ObservableProperty]
    public partial string ColumnName { get; set; }

    /// <summary>Replaces the columns with those stored.</summary>
    public void Load(IEnumerable<ClassTableColumn> columns)
    {
        ChangeMany(() =>
        {
            Columns.Clear();
            foreach (ClassTableColumn column in columns)
            {
                Columns.Add(TableColumn.From(column));
            }
        });
        SelectedColumn = null;
        ColumnName = "";
    }

    /// <summary>The columns to store, their names and values trimmed when <paramref name="trim"/>.</summary>
    public List<ClassTableColumn> ToColumns(bool trim) => [.. Columns.Select(column => column.ToColumn(trim))];

    partial void OnSelectedColumnChanged(TableColumn? value)
    {
        if (value is not null)
        {
            ColumnName = value.Name;
        }
    }

    /// <summary>A new column, before the spell slots (which stay at the end of the table), with "—" at every level.</summary>
    [RelayCommand]
    private async Task AddColumnAsync()
    {
        if (await NameTypedAsync() is not { } name)
        {
            return;
        }

        int index = Columns.ToList().FindIndex(column => column.IsSpellSlot);
        TableColumn added = TableColumn.New(name);
        Columns.Insert(index < 0 ? Columns.Count : index, added);
        SelectedColumn = added;
    }

    private bool HasSelection() => SelectedColumn is not null;

    [RelayCommand(CanExecute = nameof(HasSelection))]
    private async Task RenameColumnAsync()
    {
        if (await NameTypedAsync() is { } name)
        {
            SelectedColumn!.Name = name;
            Changed?.Invoke(this, EventArgs.Empty);
        }
    }

    [RelayCommand(CanExecute = nameof(HasSelection))]
    private async Task RemoveColumnAsync()
    {
        TableColumn column = SelectedColumn!;
        if (await _dialogs.ConfirmAsync(DialogTitle, $"Remove the column \"{column.Name}\"?", "Remove"))
        {
            Columns.Remove(column);
            SelectedColumn = null;
        }
    }

    /// <summary>Adds the spell slot columns that are missing, and puts all of them last, in level order.</summary>
    [RelayCommand]
    private void AddSpellSlots()
    {
        HashSet<string> present = [.. Columns.Where(column => column.IsSpellSlot).Select(column => column.Name)];
        List<TableColumn> slots =
        [
            .. Columns.Where(column => column.IsSpellSlot),
            .. SpellSlotLevels.Where(level => !present.Contains(level)).Select(level => TableColumn.New(level, ClassTableColumn.SpellSlotsGroup)),
        ];
        ChangeMany(() =>
        {
            foreach (TableColumn slot in slots.OrderBy(column => IndexOfLevel(column.Name)))
            {
                Columns.Remove(slot);
                Columns.Add(slot);
            }
        });
    }

    private void ChangeMany(Action change)
    {
        _isChangingMany = true;
        try
        {
            change();
        }
        finally
        {
            _isChangingMany = false;
        }

        Changed?.Invoke(this, EventArgs.Empty);
    }

    private static int IndexOfLevel(string name)
    {
        for (int index = 0; index < SpellSlotLevels.Count; index++)
        {
            if (SpellSlotLevels[index] == name)
            {
                return index;
            }
        }

        return SpellSlotLevels.Count;
    }

    private async Task<string?> NameTypedAsync()
    {
        string name = ColumnName.Trim();
        if (name.Length > 0)
        {
            return name;
        }

        await _dialogs.ShowMessageAsync(DialogTitle, "Type the column name first.");
        return null;
    }

    private void OnColumnsChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        foreach (TableColumn column in e.NewItems?.OfType<TableColumn>() ?? [])
        {
            column.ValueChanged -= OnValueChanged;
            column.ValueChanged += OnValueChanged;
        }

        if (!_isChangingMany)
        {
            Changed?.Invoke(this, EventArgs.Empty);
        }
    }

    private void OnValueChanged(object? sender, EventArgs e) => Changed?.Invoke(this, EventArgs.Empty);
}
