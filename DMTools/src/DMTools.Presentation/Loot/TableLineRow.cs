using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using DMTools.Core.Loot;
using DMTools.Domain.Loot;

namespace DMTools.Presentation.Loot;

/// <summary>
/// A line of a loot table: its entry, weight, quantity and chance. A weight or a quantity committed (the field left, or
/// Enter) and different is saved at once: a weight that is not a whole number goes back to the one before, below 0 is 0;
/// a quantity that is not dice is "1".
/// </summary>
public sealed partial class TableLineRow : ObservableObject
{
    private readonly Action<Guid, Action<LootTableEntry>> _save;
    private int _weight;
    private string _quantity;

    /// <param name="entry">The line as read.</param>
    /// <param name="item">The item it is linked to, as read; null for a line that is a name only.</param>
    /// <param name="save">Saves a change of the line: given its id and the change, applied to the line read again.</param>
    public TableLineRow(LootTableEntry entry, Item? item, Action<Guid, Action<LootTableEntry>> save)
    {
        ArgumentNullException.ThrowIfNull(entry);
        EntryId = entry.Id;
        ItemId = item?.Id ?? Guid.Empty;
        Name = entry.Name;
        Rarity = item is { IsMagic: true } ? item.Rarity : "";
        _save = save;
        _weight = entry.Weight;
        _quantity = entry.Quantity;
        WeightText = _weight.ToString(CultureInfo.InvariantCulture);
        QuantityText = _quantity;
        Chance = "";
    }

    /// <summary>The weight or the quantity was saved (the chances change).</summary>
    public event EventHandler? Saved;

    public Guid EntryId { get; }

    /// <summary>The linked item's id; <see cref="Guid.Empty"/> for a name only.</summary>
    public Guid ItemId { get; }

    public string Name { get; }

    /// <summary>The rarity of a magic item; empty otherwise.</summary>
    public string Rarity { get; }

    public int Weight => _weight;

    /// <summary>The weight as typed; committed, it is saved (or put back).</summary>
    [ObservableProperty]
    public partial string WeightText { get; set; }

    /// <summary>A number or dice: 1, 2, 1d4, 2d6+1; committed, it is saved ("1" when it is not dice).</summary>
    [ObservableProperty]
    public partial string QuantityText { get; set; }

    /// <summary>"12.5 %", or "—" when every weight is 0.</summary>
    [ObservableProperty]
    public partial string Chance { get; set; }

    partial void OnWeightTextChanged(string value)
    {
        int weight = int.TryParse(value.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out int typed) ? Math.Max(0, typed) : _weight;
        if (weight != _weight)
        {
            _weight = weight;
            _save(EntryId, entry => entry.Weight = weight);
            Saved?.Invoke(this, EventArgs.Empty);
        }

        WeightText = _weight.ToString(CultureInfo.InvariantCulture);
    }

    partial void OnQuantityTextChanged(string value)
    {
        string quantity = DiceExpression.IsValid(value.Trim()) ? value.Trim() : "1";
        if (quantity != _quantity)
        {
            _quantity = quantity;
            _save(EntryId, entry => entry.Quantity = quantity);
            Saved?.Invoke(this, EventArgs.Empty);
        }

        QuantityText = _quantity;
    }
}
