using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using DMTools.Core.Persistence;
using DMTools.Domain.Loot;
using DMTools.Presentation.Dialogs;

namespace DMTools.Presentation.Loot;

/// <summary>
/// The loot tables: the list, the name box (Enter or leaving it renames), new, delete, the lines of the table chosen
/// (weight, quantity, chance; remove; add by name) and how many rolls. A DMG table warns before a rename or a delete:
/// hoard treasure rolls find it by its name.
/// </summary>
public sealed partial class LootTablesPanel : ObservableObject
{
    public const string NewTableName = "New loot table";
    public const string NoTableChosen = "Select or create a loot table";

    private const string HoardWarning = "Hoard treasure rolls find the DMG tables by their name: they will no longer roll on it.";

    private readonly ILootTableRepository _tables;
    private readonly IDialogService _dialogs;
    private LootLibrary _library = LootLibrary.Empty;

    public LootTablesPanel(ILootTableRepository tables, IDialogService dialogs)
    {
        _tables = tables;
        _dialogs = dialogs;
        Tables = [];
        Lines = [];
        TableName = NewLineName = "";
        RollCountText = "1";
    }

    /// <summary>A line was chosen (the details show its item, or its name).</summary>
    public event EventHandler<TableLineRow>? Chosen;

    /// <summary>A new table was made: its name is ready to be typed.</summary>
    public event EventHandler? NameReadyToType;

    /// <summary>A table was made, renamed or deleted (the rolls must see the tables as they are now).</summary>
    public event EventHandler? TablesChanged;

    /// <summary>The tables: the user's own first.</summary>
    [ObservableProperty]
    public partial IReadOnlyList<LootTable> Tables { get; private set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Heading), nameof(SourceLine), nameof(Description))]
    [NotifyCanExecuteChangedFor(nameof(DeleteTableCommand), nameof(AddLineCommand))]
    public partial LootTable? SelectedTable { get; set; }

    /// <summary>The chosen table's name as typed; committed with Enter or by leaving the box.</summary>
    [ObservableProperty]
    public partial string TableName { get; set; }

    public string Heading => SelectedTable?.Name ?? NoTableChosen;

    /// <summary>"DMG table"; empty for one of the user's.</summary>
    public string SourceLine => SelectedTable is { Source.Length: > 0 } table ? table.Source + " table" : "";

    public string Description => SelectedTable?.Description ?? "";

    [ObservableProperty]
    public partial IReadOnlyList<TableLineRow> Lines { get; private set; }

    [ObservableProperty]
    public partial TableLineRow? SelectedLine { get; set; }

    /// <summary>"3d6*10 gp", "Spell Scroll (2nd Level)", "Weapon +1"... (linked to the item of that name when there is one).</summary>
    [ObservableProperty]
    public partial string NewLineName { get; set; }

    /// <summary>How many rolls on the table (1 to 100).</summary>
    [ObservableProperty]
    public partial string RollCountText { get; set; }

    /// <summary>Shows the library read last, keeping the table chosen; its lines are read again.</summary>
    public void Load(LootLibrary library)
    {
        ArgumentNullException.ThrowIfNull(library);
        _library = library;
        Guid? chosen = SelectedTable?.Id;
        Tables = library.Tables;
        Select(chosen);
    }

    /// <summary>Chooses the first table when none is (opening the tables).</summary>
    public void ChooseFirstWhenNone()
    {
        if (SelectedTable is null && Tables.Count > 0)
        {
            SelectedTable = Tables[0];
        }
    }

    /// <summary>Forgets the line chosen (another list's line is shown in the details).</summary>
    public void Unselect() => SelectedLine = null;

    /// <summary>The number of rolls typed, brought into 1 to 100 (the box shows it).</summary>
    public int TakeRollCount()
    {
        int count = LootText.Count(RollCountText);
        RollCountText = count.ToString(CultureInfo.InvariantCulture);
        return count;
    }

    /// <summary>A line added to a table, last; linked to the first item with this name (ignoring case).</summary>
    public void AddLine(LootTable table, string name, Item? item)
    {
        ArgumentNullException.ThrowIfNull(table);
        IReadOnlyList<LootTableEntry> lines = _tables.GetEntries(table.Id);
        var entry = new LootTableEntry
        {
            LootTableId = table.Id,
            ItemId = item?.Id ?? Guid.Empty,
            Name = item?.Name ?? name,
            SortOrder = lines.Count == 0 ? 0 : lines.Max(line => line.SortOrder) + 1,
        };
        _tables.SaveEntry(entry);
        if (table.Id == SelectedTable?.Id)
        {
            ReadLines();
        }
    }

    partial void OnSelectedTableChanged(LootTable? value)
    {
        TableName = value?.Name ?? "";
        ReadLines();
    }

    partial void OnSelectedLineChanged(TableLineRow? value)
    {
        if (value is not null)
        {
            Chosen?.Invoke(this, value);
        }
    }

    [RelayCommand]
    private void NewTable()
    {
        var table = new LootTable { Name = NewTableName };
        _tables.SaveTable(table);
        Tables = _tables.GetTables();
        Select(table.Id);
        TablesChanged?.Invoke(this, EventArgs.Empty);
        NameReadyToType?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>Renames the chosen table as typed; an empty name puts its name back; a DMG table asks first.</summary>
    [RelayCommand]
    private async Task RenameTableAsync()
    {
        if (SelectedTable is not { } table)
        {
            return;
        }

        string name = TableName.Trim();
        if (name.Length == 0 || name == table.Name)
        {
            TableName = table.Name;
            return;
        }

        if (IsDungeonMastersGuide(table)
            && !await _dialogs.ConfirmAsync("Rename DMG table", $"Rename \"{table.Name}\"? {HoardWarning}", "Rename"))
        {
            // Only when the table is still the one chosen: leaving the box for another table started this question.
            if (SelectedTable?.Id == table.Id)
            {
                TableName = table.Name;
            }

            return;
        }

        // The table read again: nothing else of it is written back; the table chosen meanwhile stays chosen.
        if (_tables.GetTables().FirstOrDefault(found => found.Id == table.Id) is not { } stored)
        {
            return;
        }

        stored.Name = name;
        _tables.SaveTable(stored);
        Guid? chosen = SelectedTable?.Id;
        Tables = _tables.GetTables();
        Select(chosen);
        TablesChanged?.Invoke(this, EventArgs.Empty);
    }

    private bool HasTable() => SelectedTable is not null;

    [RelayCommand(CanExecute = nameof(HasTable))]
    private async Task DeleteTableAsync()
    {
        LootTable table = SelectedTable!;
        string warning = IsDungeonMastersGuide(table) ? " " + HoardWarning + " A deleted DMG table does not come back." : "";
        if (!await _dialogs.ConfirmAsync("Delete loot table", $"Delete the loot table \"{table.Name}\"?{warning}", "Delete"))
        {
            return;
        }

        _tables.DeleteTable(table.Id);
        Tables = _tables.GetTables();
        Select(null);
        ChooseFirstWhenNone();
        TablesChanged?.Invoke(this, EventArgs.Empty);
    }

    [RelayCommand]
    private void RemoveLine(TableLineRow row)
    {
        _tables.DeleteEntry(row.EntryId);
        ReadLines();
    }

    [RelayCommand(CanExecute = nameof(HasTable))]
    private void AddLine()
    {
        string name = NewLineName.Trim();
        if (name.Length == 0)
        {
            return;
        }

        Item? item = _library.Items.FirstOrDefault(found => string.Equals(found.Name, name, StringComparison.OrdinalIgnoreCase));
        AddLine(SelectedTable!, name, item);
        NewLineName = "";
    }

    private static bool IsDungeonMastersGuide(LootTable table) => table.Source == LootTable.DungeonMastersGuideSource;

    /// <summary>Chooses a table as read now; its lines are read again (by the change, or here when it is the same object).</summary>
    private void Select(Guid? tableId)
    {
        LootTable? table = Tables.FirstOrDefault(found => found.Id == tableId);
        bool isTheSame = ReferenceEquals(table, SelectedTable);
        SelectedTable = table;
        if (isTheSame)
        {
            ReadLines();
        }
    }

    /// <summary>The chosen table's lines as they are now in the database.</summary>
    private void ReadLines()
    {
        IReadOnlyList<LootTableEntry> entries = SelectedTable is { } table ? _tables.GetEntries(table.Id) : [];
        Lines = [.. entries.Select(entry => Watched(new TableLineRow(entry, _library.FindItem(entry.ItemId), SaveLine)))];
        UpdateChances();
    }

    private TableLineRow Watched(TableLineRow row)
    {
        row.Saved += (_, _) => UpdateChances();
        return row;
    }

    /// <summary>Saves a change of a line, applied to the line read again (nothing else of it is written back).</summary>
    private void SaveLine(Guid entryId, Action<LootTableEntry> change)
    {
        if (SelectedTable is not { } table || _tables.GetEntries(table.Id).FirstOrDefault(entry => entry.Id == entryId) is not { } entry)
        {
            return;
        }

        change(entry);
        _tables.SaveEntry(entry);
    }

    private void UpdateChances()
    {
        int total = Lines.Sum(line => Math.Max(0, line.Weight));
        foreach (TableLineRow line in Lines)
        {
            line.Chance = total > 0 ? (100.0 * Math.Max(0, line.Weight) / total).ToString("0.#", CultureInfo.InvariantCulture) + " %" : "—";
        }
    }
}
