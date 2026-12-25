using CommunityToolkit.Mvvm.ComponentModel;
using DMTools.Domain.Characters;

namespace DMTools.Presentation.Combat;

/// <summary>A character in the Initiative Manager's players list, with the initiative typed or rolled before "+" adds it.</summary>
public sealed partial class PlayerRow(PlayerCharacter character) : ObservableObject
{
    public PlayerCharacter Character { get; } = character;

    public string Name => Character.Name;

    /// <summary>"AC 16 · Bonus +3".</summary>
    public string Summary => $"AC {Character.ArmorClass} \u00B7 Bonus {(Character.InitiativeBonus >= 0 ? "+" : "")}{Character.InitiativeBonus}";

    [ObservableProperty]
    public partial int Initiative { get; set; }

    /// <summary>Already in the fight: it cannot be added twice.</summary>
    public bool IsInTheFight { get; init; }
}
