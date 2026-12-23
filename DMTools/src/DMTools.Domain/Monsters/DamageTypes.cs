namespace DMTools.Domain.Monsters;

/// <summary>The damage types of the books, including the combined ones of stat blocks ("... from Nonmagical Attacks").</summary>
public static class DamageTypes
{
    public static readonly IReadOnlyList<string> All =
    [
        "Acid",
        "Bludgeoning",
        "Cold",
        "Fire",
        "Force",
        "Lightning",
        "Necrotic",
        "Piercing",
        "Poison",
        "Psychic",
        "Radiant",
        "Slashing",
        "Thunder",
        "Bludgeoning, Piercing, and Slashing from Nonmagical Attacks",
        "Bludgeoning, Piercing, and Slashing from Nonmagical Attacks that aren't Silvered",
        "Bludgeoning, Piercing, and Slashing from Nonmagical Attacks that aren't Adamantine",
        "Bludgeoning, Piercing, and Slashing from Nonmagical Attacks that aren't Adamantine or Silvered",
        "Bludgeoning, Piercing, and Slashing from Nonmagical Attacks not made with Living Wood Weapons",
        "Bludgeoning, Piercing, and Slashing from Nonmagical Attacks while in Dim Light or Darkness",
        "Bludgeoning, Piercing, and Slashing while in Dim Light or Darkness",
        "Bludgeoning, Piercing, and Slashing from Magic Weapons",
        "Bludgeoning, Piercing, and Slashing from Metal Weapons",
        "Piercing and Slashing from Nonmagical Attacks that aren't Adamantine",
        "Bludgeoning from Nonmagical Attacks",
        "Slashing from Nonmagical Attacks that aren't Silvered",
        "Piercing from Magic Weapons Wielded by Good Creatures",
        "Damage from Spells",
        "One of: Acid, Cold, Fire, Lightning, or Poison",
    ];
}
