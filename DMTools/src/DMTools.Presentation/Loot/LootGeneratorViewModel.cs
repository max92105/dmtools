using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using DMTools.Core.Loot;
using DMTools.Core.Persistence;
using DMTools.Domain.Loot;
using DMTools.Presentation.Dialogs;
using DMTools.Presentation.Navigation;
using DMTools.Presentation.Notices;
using DMTools.Presentation.Services;

namespace DMTools.Presentation.Loot;

/// <summary>
/// The Loot Generator: the item library (filtered, rolled at random), the loot tables and the treasure of the Dungeon
/// Master's Guide; the details of what is chosen, and the rolled loot of the session. The parts never hold each other:
/// the page gives them the library it read, hears what they choose, and does what needs several of them.
/// </summary>
public sealed partial class LootGeneratorViewModel : PageViewModel, IDisposable
{
    public const int ItemsMode = 0;
    public const int TablesMode = 1;
    public const int TreasureMode = 2;

    private readonly IItemRepository _items;
    private readonly ISpellRepository _spells;
    private readonly ILootTableRepository _tables;
    private readonly ITreasureTableRepository _treasureTables;
    private readonly LootSession _session;
    private readonly IDiceRoller _dice;
    private readonly INavigationService _navigation;
    private readonly IDialogService _dialogs;
    private readonly INoticeService _notices;

    /// <summary>The item to show when the page is shown again (the one the editor saved).</summary>
    private Guid? _itemToShow;

    public LootGeneratorViewModel(
        IItemRepository items,
        ISpellRepository spells,
        ILootTableRepository tables,
        ITreasureTableRepository treasureTables,
        LootSession session,
        IDiceRoller dice,
        INavigationService navigation,
        IDialogService dialogs,
        IClipboardService clipboard,
        INoticeService notices,
        TimeProvider time)
    {
        _navigation = navigation;
        _dialogs = dialogs;
        _notices = notices;
        _items = items;
        _spells = spells;
        _tables = tables;
        _treasureTables = treasureTables;
        _session = session;
        _dice = dice;
        Library = LootLibrary.Empty;
        ItemList = new ItemListPanel(time);
        Rolled = new RolledLootPanel(session, clipboard, notices);
        ItemList.Chosen += (_, item) => ShowItemOfTheList(item);
        Rolled.Chosen += (_, row) => ShowRolled(row);
        Details.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(LootDetails.Item))
            {
                EditItemCommand.NotifyCanExecuteChanged();
                CopyItemCommand.NotifyCanExecuteChanged();
                DeleteItemCommand.NotifyCanExecuteChanged();
            }
        };
        RandomCountText = "3";
    }

    public override string Title => "Loot Generator";

    /// <summary>What the page read when it was shown last.</summary>
    public LootLibrary Library { get; private set; }

    /// <summary>Items, loot tables or treasure.</summary>
    [ObservableProperty]
    public partial int Mode { get; set; }

    public ItemListPanel ItemList { get; }

    public LootDetails Details { get; } = new();

    public RolledLootPanel Rolled { get; }

    /// <summary>How many different items "Roll random" picks among those listed (1 to 100).</summary>
    [ObservableProperty]
    public partial string RandomCountText { get; set; }

    public override void OnShown() => Reload();

    public void Dispose()
    {
        ItemList.Dispose();
        Rolled.Dispose();
    }

    /// <summary>Picks different items at random among those listed, into the rolled loot.</summary>
    [RelayCommand]
    private void RollRandom()
    {
        int count = LootText.Count(RandomCountText);
        RandomCountText = count.ToString(System.Globalization.CultureInfo.InvariantCulture);
        List<Item> picked = RandomPicks.PickDistinct(ItemList.Items.Select(row => row.Item), count, _dice);
        _session.Add(picked.Select(item => new RolledLoot { Name = item.Name, Item = item, Quantity = 1 }));
    }

    [RelayCommand]
    private async Task NewItemAsync() =>
        await _navigation.NavigateToAsync<ItemEditorViewModel>(editor => editor.StartNew(Library.Items, ShowAfterSave));

    private bool HasItem() => Details.Item is not null;

    [RelayCommand(CanExecute = nameof(HasItem))]
    private async Task EditItemAsync()
    {
        Item item = Details.Item!;
        await _navigation.NavigateToAsync<ItemEditorViewModel>(editor => editor.Open(item, Library.Items, ShowAfterSave));
    }

    [RelayCommand(CanExecute = nameof(HasItem))]
    private async Task CopyItemAsync()
    {
        Item item = Details.Item!;
        await _navigation.NavigateToAsync<ItemEditorViewModel>(editor => editor.StartHomebrewCopyOf(item, Library.Items, ShowAfterSave));
    }

    /// <summary>Deletes the item shown; the loot tables keep its lines, as names only.</summary>
    [RelayCommand(CanExecute = nameof(HasItem))]
    private async Task DeleteItemAsync()
    {
        Item item = Details.Item!;
        if (!await _dialogs.ConfirmAsync("Delete item",
                $"Delete \"{item.Name}\" from the item list?{Environment.NewLine}{Environment.NewLine}Loot tables that contain it keep the line, as a name-only entry.",
                "Delete"))
        {
            return;
        }

        _items.Delete(item.Id);
        _notices.Show(item.Name + " deleted.");
        Details.ShowMessage(LootDetails.NothingChosen);
        Reload();
    }

    private void ShowAfterSave(Guid itemId) => _itemToShow = itemId;

    /// <summary>Reads everything again: nothing the page holds is older than the database.</summary>
    private void Reload()
    {
        Library = new LootLibrary(_items.GetAll(), _spells.GetAll(), _tables.GetTables(), _treasureTables.GetAll());
        ItemList.Load(Library.Items);
        if (_itemToShow is { } saved)
        {
            _itemToShow = null;
            ItemList.Select(saved);
            ShowLibraryItem(saved, canAddToTable: true, "");
        }
        else if (Details.Item is { } shown)
        {
            ShowLibraryItem(shown.Id, Details.CanAddToTable, shown.Name);
        }
    }

    private void ShowItemOfTheList(Item item)
    {
        Rolled.SelectedRow = null;
        Details.ShowItem(item, canAddToTable: true);
    }

    private void ShowRolled(RolledLootRow row)
    {
        ItemList.Unselect();
        RolledLoot loot = row.Kept.Loot;
        if (loot.Spell is { } spell)
        {
            Details.ShowSpell(spell, loot.Item?.Name ?? SpellScrolls.NameOf(spell.Level));
        }
        else if (loot.IsCoins())
        {
            Details.ShowMessage($"{row.QuantityText} ({Coins.NameOf(loot.Coin)}) — worth {LootText.Gold(row.Kept.TotalValueGp ?? 0)}.");
        }
        else
        {
            ShowLibraryItem(loot.Item?.Id ?? Guid.Empty, canAddToTable: false, loot.Name);
        }
    }

    /// <summary>The item as read last; a name only when it is not (or no longer) in the library.</summary>
    private void ShowLibraryItem(Guid itemId, bool canAddToTable, string name)
    {
        if (Library.FindItem(itemId) is { } item)
        {
            Details.ShowItem(item, canAddToTable);
        }
        else
        {
            Details.ShowMessage(name + " — not in the item list (no details).");
        }
    }
}
