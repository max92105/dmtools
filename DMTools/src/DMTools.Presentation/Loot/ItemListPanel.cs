using System.ComponentModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using DMTools.Domain.Loot;
using DMTools.Presentation.Threading;

namespace DMTools.Presentation.Loot;

/// <summary>
/// The item library of the Loot Generator, filtered: search, rarities, category, attunement, source and "magic items
/// only"; the count; the item chosen.
/// </summary>
public sealed partial class ItemListPanel : ObservableObject, IDisposable
{
    public const string All = "All";
    public const string AnyAttunement = "Any";
    public const string RequiresAttunement = "Requires attunement";
    public const string NoAttunement = "No attunement";
    public const string NoItemYet = "No items yet: + New Homebrew Item creates one.";

    /// <summary>How long typing must pause before the list is filtered.</summary>
    public static readonly TimeSpan SearchPause = TimeSpan.FromMilliseconds(200);

    /// <summary>From this length, the search also looks in the descriptions.</summary>
    public const int DescriptionSearchMinimum = 3;

    private readonly DelayedAction _search;
    private IReadOnlyList<Item> _allItems = [];
    private bool _isResetting;

    public ItemListPanel(TimeProvider time)
    {
        _search = new DelayedAction(time, SearchPause, Filter);
        RarityChips = [.. Rarities.Filters.Select(rarity => new RarityChip(rarity))];
        foreach (RarityChip chip in RarityChips)
        {
            chip.PropertyChanged += OnChipChanged;
        }

        Categories = Sources = [All];
        SelectedCategory = SelectedSource = All;
        SelectedAttunement = AnyAttunement;
        MagicOnly = true;
        Items = [];
        CountText = "";
        SearchText = "";
    }

    /// <summary>An item was chosen in the list (the details show it).</summary>
    public event EventHandler<Item>? Chosen;

    public static IReadOnlyList<string> AttunementChoices { get; } = [AnyAttunement, RequiresAttunement, NoAttunement];

    /// <summary>A name, or (from 3 letters) a text of a description; filtered once typing pauses.</summary>
    [ObservableProperty]
    public partial string SearchText { get; set; }

    public IReadOnlyList<RarityChip> RarityChips { get; }

    [ObservableProperty]
    public partial IReadOnlyList<string> Categories { get; private set; }

    [ObservableProperty]
    public partial string SelectedCategory { get; set; }

    [ObservableProperty]
    public partial string SelectedAttunement { get; set; }

    [ObservableProperty]
    public partial IReadOnlyList<string> Sources { get; private set; }

    [ObservableProperty]
    public partial string SelectedSource { get; set; }

    [ObservableProperty]
    public partial bool MagicOnly { get; set; }

    [ObservableProperty]
    public partial IReadOnlyList<ItemRow> Items { get; private set; }

    [ObservableProperty]
    public partial ItemRow? SelectedItem { get; set; }

    /// <summary>"412 items", or what to do when there is none.</summary>
    [ObservableProperty]
    public partial string CountText { get; private set; }

    /// <summary>Shows the library read last, keeping the filters and the item chosen.</summary>
    public void Load(IReadOnlyList<Item> items)
    {
        ArgumentNullException.ThrowIfNull(items);
        _allItems = items;
        _isResetting = true;
        try
        {
            Categories = Choices(items.Select(item => item.Category), SelectedCategory, out string category);
            SelectedCategory = category;
            Sources = Choices(items.Select(item => item.Source), SelectedSource, out string source);
            SelectedSource = source;
        }
        finally
        {
            _isResetting = false;
        }

        Filter();
    }

    /// <summary>Chooses an item; none when the filters hide it (the list never shows another than the details).</summary>
    public void Select(Guid itemId) => SelectedItem = Items.FirstOrDefault(row => row.Item.Id == itemId);

    /// <summary>Forgets the item chosen (another list's line is shown in the details).</summary>
    public void Unselect() => SelectedItem = null;

    public void Dispose() => _search.Dispose();

    protected override void OnPropertyChanged(PropertyChangedEventArgs e)
    {
        base.OnPropertyChanged(e);
        if (e.PropertyName == nameof(SearchText))
        {
            _search.Restart();
        }
        else if (e.PropertyName is nameof(SelectedCategory) or nameof(SelectedAttunement) or nameof(SelectedSource) or nameof(MagicOnly))
        {
            Filter();
        }
    }

    partial void OnSelectedItemChanged(ItemRow? value)
    {
        if (value is not null)
        {
            Chosen?.Invoke(this, value.Item);
        }
    }

    [RelayCommand]
    private void ClearFilters()
    {
        _isResetting = true;
        try
        {
            SearchText = "";
            foreach (RarityChip chip in RarityChips)
            {
                chip.IsChecked = false;
            }

            SelectedCategory = SelectedSource = All;
            SelectedAttunement = AnyAttunement;
            MagicOnly = true;
        }
        finally
        {
            _isResetting = false;
        }

        Filter();
    }

    /// <summary>"All", then the values found, in order; the one chosen kept when it is still there.</summary>
    private static List<string> Choices(IEnumerable<string> values, string chosen, out string kept)
    {
        List<string> choices = [All, .. values.Where(value => value.Length > 0).Distinct().Order(StringComparer.OrdinalIgnoreCase)];
        kept = choices.Contains(chosen) ? chosen : All;
        return choices;
    }

    private void OnChipChanged(object? sender, PropertyChangedEventArgs e) => Filter();

    private bool Passes(Item item, HashSet<string> rarities, string search) =>
        (!MagicOnly || item.IsMagic)
        && (rarities.Count == 0 || rarities.Contains(item.Rarity))
        && (SelectedCategory == All || item.Category == SelectedCategory)
        && (SelectedSource == All || item.Source == SelectedSource)
        && (SelectedAttunement != RequiresAttunement || item.RequiresAttunement)
        && (SelectedAttunement != NoAttunement || !item.RequiresAttunement)
        && (search.Length == 0
            || item.Name.Contains(search, StringComparison.OrdinalIgnoreCase)
            || (search.Length >= DescriptionSearchMinimum && item.Description.Contains(search, StringComparison.OrdinalIgnoreCase)));

    private void Filter()
    {
        if (_isResetting || SearchText is null)
        {
            return;
        }

        Guid? chosen = SelectedItem?.Item.Id;
        HashSet<string> rarities = [.. RarityChips.Where(chip => chip.IsChecked).Select(chip => chip.Rarity)];
        string search = SearchText.Trim();
        Items = [.. _allItems.Where(item => Passes(item, rarities, search)).Select(item => new ItemRow(item))];
        CountText = _allItems.Count == 0 ? NoItemYet : LootText.Counted(Items.Count, "item");
        SelectedItem = Items.FirstOrDefault(row => row.Item.Id == chosen);
    }
}
