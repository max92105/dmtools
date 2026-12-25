using CommunityToolkit.Mvvm.ComponentModel;
using DMTools.Core.Encounters;

namespace DMTools.Presentation.Encounters;

/// <summary>A line of the encounter being built: the monster ("(deleted)" when it is gone) and its quantity, changed in place.</summary>
public sealed partial class EncounterLineRow : ObservableObject
{
    private readonly Action<Guid, int> _onQuantityChanged;

    /// <param name="line">The line.</param>
    /// <param name="isDeleted">Its monster was deleted since.</param>
    /// <param name="onQuantityChanged">Told the quantity typed.</param>
    public EncounterLineRow(EncounterLine line, bool isDeleted, Action<Guid, int> onQuantityChanged)
    {
        ArgumentNullException.ThrowIfNull(line);
        MonsterId = line.MonsterId;
        IsDeleted = isDeleted;
        string name = line.MonsterName.Length > 0 ? line.MonsterName : UnknownMonster;
        Name = isDeleted ? name + " (deleted)" : name;
        Quantity = line.Quantity;
        // Told only of what is typed afterwards.
        _onQuantityChanged = onQuantityChanged;
    }

    /// <summary>The name shown for a line whose name was not kept (the line keeps it empty).</summary>
    public const string UnknownMonster = "Unknown monster";

    /// <summary>What a deleted monster's line says when pointed at.</summary>
    public const string DeletedText = "This monster was deleted since the encounter was saved: the line is kept, and left out of a fight.";

    public Guid MonsterId { get; }

    /// <summary>The tip of a line: <see cref="DeletedText"/> for a deleted monster's, none otherwise.</summary>
    public string? Tip => IsDeleted ? DeletedText : null;

    /// <summary>"Goblin", "Old Goblin (deleted)".</summary>
    public string Name { get; }

    public bool IsDeleted { get; }

    [ObservableProperty]
    public partial int Quantity { get; set; }

    partial void OnQuantityChanged(int value) => _onQuantityChanged?.Invoke(MonsterId, value);
}
