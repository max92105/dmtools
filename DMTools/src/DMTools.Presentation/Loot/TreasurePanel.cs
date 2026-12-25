using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using DMTools.Core.Loot;
using DMTools.Domain.Loot;
using DMTools.Domain.Spells;

namespace DMTools.Presentation.Loot;

/// <summary>
/// The treasure of the Dungeon Master's Guide: individual treasure or hoards by challenge rating; coins of a dice
/// expression; spell scrolls of a level, from a class list. The page rolls what is chosen here.
/// </summary>
public sealed partial class TreasurePanel : ObservableObject
{
    public const string AnyClass = "Any class";
    public const string NoTreasureTables = "No treasure tables: the database has none.";
    public const string NoSpells = "No spells: the database has none, so spell scrolls have no spell.";
    public const string NotDice = "Enter a number or dice, e.g. 150, 2d6, 4d6*100.";

    private IReadOnlyList<TreasureTable> _treasureTables = [];

    public TreasurePanel()
    {
        Bands = [];
        CountText = ScrollCountText = "1";
        CoinDice = "3d6*10";
        SelectedCoin = Coins.Gold;
        ScrollClasses = [AnyClass];
        SelectedScrollClass = AnyClass;
        SelectedScrollLevel = ScrollLevels[1];
        MissingTables = MissingSpells = "";
    }

    /// <summary>Hoards (coins, gems, art objects and magic items); else the coins each creature carries.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CountLabel))]
    public partial bool IsHoard { get; set; }

    /// <summary>The challenge rating bands of the kind chosen.</summary>
    [ObservableProperty]
    public partial IReadOnlyList<TreasureTable> Bands { get; private set; }

    [ObservableProperty]
    public partial TreasureTable? SelectedBand { get; set; }

    /// <summary>How many creatures, or hoards (1 to 100).</summary>
    [ObservableProperty]
    public partial string CountText { get; set; }

    public string CountLabel => IsHoard ? "HOARDS" : "CREATURES";

    /// <summary>A number or dice: 150, 2d6, 4d6*100.</summary>
    [ObservableProperty]
    public partial string CoinDice { get; set; }

    public static IReadOnlyList<string> CoinChoices => Coins.All;

    [ObservableProperty]
    public partial string SelectedCoin { get; set; }

    /// <summary>"Cantrip", "1st level"... "9th level".</summary>
    public static IReadOnlyList<string> ScrollLevels { get; } = [.. Enumerable.Range(0, 10).Select(Spell.LevelText)];

    [ObservableProperty]
    public partial string SelectedScrollLevel { get; set; }

    /// <summary>"Any class", then the classes of the spells.</summary>
    [ObservableProperty]
    public partial IReadOnlyList<string> ScrollClasses { get; private set; }

    [ObservableProperty]
    public partial string SelectedScrollClass { get; set; }

    /// <summary>How many scrolls (1 to 100).</summary>
    [ObservableProperty]
    public partial string ScrollCountText { get; set; }

    /// <summary>What to know when the database has no treasure tables; empty otherwise.</summary>
    [ObservableProperty]
    public partial string MissingTables { get; private set; }

    [ObservableProperty]
    public partial string MissingSpells { get; private set; }

    /// <summary>The level of the scroll chosen (0 for a cantrip).</summary>
    public int ScrollLevel => Math.Max(0, ScrollLevels.ToList().IndexOf(SelectedScrollLevel));

    /// <summary>The class list chosen; empty for any class.</summary>
    public string ScrollClass => SelectedScrollClass == AnyClass ? "" : SelectedScrollClass;

    /// <summary>Shows the library read last, keeping what was chosen.</summary>
    /// <param name="library">The library.</param>
    /// <param name="spellClasses">The classes of the spells (the scroll's class list).</param>
    public void Load(LootLibrary library, IReadOnlyList<string> spellClasses)
    {
        ArgumentNullException.ThrowIfNull(library);
        _treasureTables = library.TreasureTables;
        MissingTables = _treasureTables.Count == 0 ? NoTreasureTables : "";
        MissingSpells = library.Spells.Count == 0 ? NoSpells : "";
        string chosenClass = SelectedScrollClass;
        ScrollClasses = [AnyClass, .. spellClasses];
        SelectedScrollClass = ScrollClasses.Contains(chosenClass) ? chosenClass : AnyClass;
        RefreshBands();
    }

    /// <summary>A count typed in a box, brought into 1 to 100 (the box shows it).</summary>
    public int TakeCount() => Take(CountText, count => CountText = count);

    public int TakeScrollCount() => Take(ScrollCountText, count => ScrollCountText = count);

    partial void OnIsHoardChanged(bool value) => RefreshBands();

    private static int Take(string typed, Action<string> show)
    {
        int count = LootText.Count(typed);
        show(count.ToString(CultureInfo.InvariantCulture));
        return count;
    }

    /// <summary>The bands of the kind chosen, keeping the same lowest challenge rating.</summary>
    private void RefreshBands()
    {
        int? minimum = SelectedBand?.MinCr;
        string kind = IsHoard ? TreasureTable.HoardKind : TreasureTable.IndividualKind;
        Bands = [.. _treasureTables.Where(table => table.Kind == kind).OrderBy(table => table.MinCr)];
        SelectedBand = Bands.FirstOrDefault(table => table.MinCr == minimum) ?? (Bands.Count > 0 ? Bands[0] : null);
    }
}
