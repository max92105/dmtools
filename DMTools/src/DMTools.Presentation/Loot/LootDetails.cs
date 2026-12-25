using CommunityToolkit.Mvvm.ComponentModel;
using DMTools.Domain.Loot;
using DMTools.Domain.Spells;

namespace DMTools.Presentation.Loot;

/// <summary>
/// What the details panel of the Loot Generator shows: an item of the library, the spell of a rolled scroll, or a short
/// message (a coin, a name that is not an item, nothing chosen).
/// </summary>
public sealed partial class LootDetails : ObservableObject
{
    public const string NothingChosen = "Select an item to see its details.";

    public LootDetails()
    {
        Heading = RarityLine = Rarity = Meta = Properties = Description = "";
        Message = NothingChosen;
    }

    /// <summary>An item or a spell is shown (else the message).</summary>
    [ObservableProperty]
    public partial bool HasEntry { get; private set; }

    [ObservableProperty]
    public partial string Heading { get; private set; }

    /// <summary>"Rare (requires attunement by a wizard)", or "3rd-level evocation".</summary>
    [ObservableProperty]
    public partial string RarityLine { get; private set; }

    /// <summary>The rarity of a magic item, for its colour; empty otherwise.</summary>
    [ObservableProperty]
    public partial string Rarity { get; private set; }

    /// <summary>"Wondrous Item · DMG · 500 gp · 1 lb.".</summary>
    [ObservableProperty]
    public partial string Meta { get; private set; }

    [ObservableProperty]
    public partial string Properties { get; private set; }

    [ObservableProperty]
    public partial string Description { get; private set; }

    /// <summary>What is said when no item or spell is shown.</summary>
    [ObservableProperty]
    public partial string Message { get; private set; }

    /// <summary>The library's item shown (Edit, Copy and Delete work on it); null for a spell or a message.</summary>
    [ObservableProperty]
    public partial Item? Item { get; private set; }

    /// <summary>The item was chosen in the item list: it can be added to a table.</summary>
    [ObservableProperty]
    public partial bool CanAddToTable { get; private set; }

    public void ShowItem(Item item, bool canAddToTable)
    {
        ArgumentNullException.ThrowIfNull(item);
        string attunement = item.RequiresAttunement
            ? " (requires attunement" + (item.AttunementNote.Length > 0 ? " " + item.AttunementNote : "") + ")"
            : "";
        Show(item.Name, item.Rarity + attunement, item.IsMagic ? item.Rarity : "",
            Join(item.Category, item.Source, item.ValueGp is { } value ? LootText.Gold(value) : "", item.Weight is { } weight ? LootText.Pounds(weight) : ""),
            item.Properties, item.Description);
        Item = item;
        CanAddToTable = canAddToTable;
    }

    /// <summary>The spell of a rolled spell scroll.</summary>
    /// <param name="spell">The spell.</param>
    /// <param name="scrollName">"Spell Scroll (3rd Level)".</param>
    public void ShowSpell(Spell spell, string scrollName)
    {
        ArgumentNullException.ThrowIfNull(spell);
        Show(spell.Name, spell.LevelAndSchoolText(), "", Join(scrollName, spell.Classes, spell.Source),
            string.Join(Environment.NewLine, "Casting time: " + spell.CastingTime, "Range: " + spell.Range, "Components: " + spell.Components, "Duration: " + spell.Duration),
            spell.Description);
    }

    public void ShowMessage(string message)
    {
        HasEntry = false;
        Item = null;
        CanAddToTable = false;
        Message = message;
    }

    private static string Join(params string[] parts) => string.Join(" · ", parts.Where(part => part.Length > 0));

    private void Show(string heading, string rarityLine, string rarity, string meta, string properties, string description)
    {
        (Heading, RarityLine, Rarity, Meta, Properties) = (heading, rarityLine, rarity, meta, properties);
        Description = description.Length > 0 ? description : "No description.";
        Message = "";
        Item = null;
        CanAddToTable = false;
        HasEntry = true;
    }
}
