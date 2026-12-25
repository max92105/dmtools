using System.ComponentModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using DMTools.Core.Persistence;
using DMTools.Domain.Loot;
using DMTools.Domain.Sources;
using DMTools.Presentation.Dialogs;
using DMTools.Presentation.Editing;
using DMTools.Presentation.Navigation;
using DMTools.Presentation.Notices;

namespace DMTools.Presentation.Loot;

/// <summary>
/// The item editor: name, category, rarity, source, value and weight, attunement, properties and description; only the
/// fields changed are trimmed (an untouched imported item saves as it was); the leave guard.
/// </summary>
public sealed partial class ItemEditorViewModel : PageViewModel, INavigationGuard
{
    public const string NoName = "Give the item a name.";
    public const string ValueNotANumber = "The value must be a number (in gold pieces), or empty.";
    public const string WeightNotANumber = "The weight must be a number (in pounds), or empty.";
    public const string NewItemCategory = "Wondrous Item";
    public const string DefaultCategory = "Other";

    private static readonly string[] TypedFields =
    [
        nameof(ItemName), nameof(Category), nameof(Rarity), nameof(Source), nameof(ValueText), nameof(WeightText),
        nameof(RequiresAttunement), nameof(AttunementNote), nameof(Properties), nameof(Description),
    ];

    private readonly IItemRepository _items;
    private readonly IDialogService _dialogs;
    private readonly INoticeService _notices;
    private Item _loaded = new();
    private string _newTitle = "New Item";
    private Action<Guid>? _onSaved;
    private bool _loading = true;
    private bool _isUnsavedCopy;

    public ItemEditorViewModel(IItemRepository items, IDialogService dialogs, INoticeService notices)
    {
        _items = items;
        _dialogs = dialogs;
        _notices = notices;
        ItemName = Category = Rarity = Source = ValueText = WeightText = AttunementNote = Properties = Description = "";
        CategoryChoices = SourceChoices = [];
        RarityChoices = Rarities.Choices;
        Problems = [];
        _loading = false;
    }

    public override string Title => IsNew ? _newTitle : ItemName.Trim() is { Length: > 0 } name ? name : "Item";

    [ObservableProperty]
    public partial string ItemName { get; set; }

    /// <summary>Wondrous Item, Weapon, Potion...; "Other" when left empty.</summary>
    [ObservableProperty]
    public partial string Category { get; set; }

    [ObservableProperty]
    public partial string Rarity { get; set; }

    [ObservableProperty]
    public partial string Source { get; set; }

    /// <summary>In gold pieces; empty when unknown.</summary>
    [ObservableProperty]
    public partial string ValueText { get; set; }

    /// <summary>In pounds; empty when unknown.</summary>
    [ObservableProperty]
    public partial string WeightText { get; set; }

    [ObservableProperty]
    public partial bool RequiresAttunement { get; set; }

    /// <summary>"by a wizard"; only with attunement.</summary>
    [ObservableProperty]
    public partial string AttunementNote { get; set; }

    /// <summary>Damage, AC, charges...</summary>
    [ObservableProperty]
    public partial string Properties { get; set; }

    [ObservableProperty]
    public partial string Description { get; set; }

    [ObservableProperty]
    public partial IReadOnlyList<string> CategoryChoices { get; private set; }

    [ObservableProperty]
    public partial IReadOnlyList<string> SourceChoices { get; private set; }

    /// <summary>The rarities, with an unusual one of the item kept.</summary>
    [ObservableProperty]
    public partial IReadOnlyList<string> RarityChoices { get; private set; }

    /// <summary>What stops the save.</summary>
    [ObservableProperty]
    public partial IReadOnlyList<string> Problems { get; private set; }

    [ObservableProperty]
    public partial bool IsDirty { get; private set; }

    [ObservableProperty]
    public partial bool IsNew { get; private set; }

    /// <summary>Opens an item of the library.</summary>
    /// <param name="item">The item (the editor changes a copy).</param>
    /// <param name="library">The items, for the category and source suggestions.</param>
    /// <param name="onSaved">Told the item's id after each save (the page shows it).</param>
    public void Open(Item item, IEnumerable<Item> library, Action<Guid>? onSaved = null)
    {
        ArgumentNullException.ThrowIfNull(item);
        Load(Copies.Of(item), library, isNew: false, onSaved);
    }

    /// <summary>Starts a new homebrew item: an uncommon wondrous item.</summary>
    public void StartNew(IEnumerable<Item> library, Action<Guid>? onSaved = null) =>
        Load(new Item { Category = NewItemCategory, Rarity = Rarities.Uncommon, IsMagic = true, Source = SourceKinds.Homebrew }, library, isNew: true, onSaved);

    /// <summary>Starts a new homebrew item filled from another one, which stays as it is.</summary>
    public void StartHomebrewCopyOf(Item item, IEnumerable<Item> library, Action<Guid>? onSaved = null)
    {
        ArgumentNullException.ThrowIfNull(item);
        Item copy = Copies.Of(item);
        copy.Id = Guid.NewGuid();
        copy.Source = SourceKinds.Homebrew;
        _newTitle = $"New Homebrew Item (from {item.Name})";
        Load(copy, library, isNew: true, onSaved, isUnsavedCopy: true);
    }

    public Task<bool> CanLeaveAsync() => UnsavedChanges.CanLeaveAsync(_dialogs, Title, IsDirty, Problems, SaveNow);

    protected override void OnPropertyChanged(PropertyChangedEventArgs e)
    {
        base.OnPropertyChanged(e);
        if (!_loading && e.PropertyName is { } name && TypedFields.Contains(name))
        {
            Refresh();
        }
    }

    private bool CanSave() => IsDirty && Problems.Count == 0;

    [RelayCommand(CanExecute = nameof(CanSave))]
    private void Save() => SaveNow();

    private void Load(Item item, IEnumerable<Item> library, bool isNew, Action<Guid>? onSaved, bool isUnsavedCopy = false)
    {
        _loaded = item;
        _onSaved = onSaved;
        _isUnsavedCopy = isUnsavedCopy;
        List<Item> items = [.. library];
        _loading = true;
        try
        {
            IsNew = isNew;
            // The choices before the values: an editable box given a new list could change the text it shows.
            CategoryChoices = Suggestions(items.Select(found => found.Category));
            SourceChoices = Suggestions(items.Select(found => found.Source));
            // Exactly as stored ("rare" too): a list without the value could not show it.
            RarityChoices = Rarities.Choices.Contains(item.Rarity) || item.Rarity.Length == 0 ? Rarities.Choices : [.. Rarities.Choices, item.Rarity];
            ItemName = item.Name;
            Category = item.Category;
            Rarity = item.Rarity;
            Source = item.Source;
            ValueText = ItemNumbers.Text(item.ValueGp);
            WeightText = ItemNumbers.Text(item.Weight);
            RequiresAttunement = item.RequiresAttunement;
            AttunementNote = item.AttunementNote;
            Properties = item.Properties;
            Description = item.Description;
        }
        finally
        {
            _loading = false;
        }

        Refresh();
    }

    private static List<string> Suggestions(IEnumerable<string> values) =>
        [.. values.Where(value => value.Length > 0).Distinct(StringComparer.OrdinalIgnoreCase).Order(StringComparer.OrdinalIgnoreCase)];

    private void SaveNow()
    {
        Item item = AsSaved();
        _items.Save(item);
        _onSaved?.Invoke(item.Id);
        _notices.Show(item.Name + " saved.");
        Load(item, [.. _items.GetAll()], isNew: false, _onSaved);
    }

    /// <summary>
    /// The item as it will be saved: each field changed since it was loaded is trimmed, an untouched one stays as it was;
    /// a category emptied is "Other"; "magic" follows a changed rarity; attunement taken away takes its restriction away.
    /// </summary>
    private Item AsSaved()
    {
        Item loaded = _loaded;
        Item saved = Copies.Of(loaded);
        saved.Name = EntryTidying.IfChanged(ItemName, loaded.Name, Trimmed);
        string category = EntryTidying.IfChanged(Category, loaded.Category, Trimmed);
        saved.Category = category.Length == 0 && Category != loaded.Category ? DefaultCategory : category;
        if (Rarity != loaded.Rarity)
        {
            saved.Rarity = Rarity.Trim();
            saved.IsMagic = Rarities.IsMagic(saved.Rarity);
        }

        saved.Source = EntryTidying.IfChanged(Source, loaded.Source, Trimmed);
        saved.ValueGp = ValueText == ItemNumbers.Text(loaded.ValueGp) ? loaded.ValueGp : Parsed(ValueText);
        saved.Weight = WeightText == ItemNumbers.Text(loaded.Weight) ? loaded.Weight : Parsed(WeightText);
        saved.RequiresAttunement = RequiresAttunement;
        saved.AttunementNote = RequiresAttunement || !loaded.RequiresAttunement
            ? EntryTidying.IfChanged(AttunementNote, loaded.AttunementNote, Trimmed)
            : "";
        saved.Properties = EntryTidying.IfChanged(Properties, loaded.Properties, Trimmed);
        saved.Description = EntryTidying.IfChanged(Description, loaded.Description, Trimmed);
        return saved;
    }

    private static string Trimmed(string text) => text.Trim();

    private static decimal? Parsed(string typed) => ItemNumbers.TryParse(typed, out decimal? number) ? number : null;

    private void Refresh()
    {
        IsDirty = _isUnsavedCopy || Copies.TextOf(AsTyped()) != Copies.TextOf(AsTypedWhenLoaded());
        List<string> problems = [];
        if (ItemName.Trim().Length == 0)
        {
            problems.Add(NoName);
        }

        if (!ItemNumbers.TryParse(ValueText, out _))
        {
            problems.Add(ValueNotANumber);
        }

        if (!ItemNumbers.TryParse(WeightText, out _))
        {
            problems.Add(WeightNotANumber);
        }

        Problems = problems;
        SaveCommand.NotifyCanExecuteChanged();
        OnPropertyChanged(nameof(Title));
    }

    private object AsTyped() =>
        new { ItemName, Category, Rarity, Source, ValueText, WeightText, RequiresAttunement, AttunementNote, Properties, Description };

    private object AsTypedWhenLoaded() => new
    {
        ItemName = _loaded.Name,
        Category = _loaded.Category,
        Rarity = _loaded.Rarity,
        Source = _loaded.Source,
        ValueText = ItemNumbers.Text(_loaded.ValueGp),
        WeightText = ItemNumbers.Text(_loaded.Weight),
        _loaded.RequiresAttunement,
        _loaded.AttunementNote,
        _loaded.Properties,
        _loaded.Description,
    };
}
