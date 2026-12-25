using Newtonsoft.Json;

namespace DMTools.Migrations.FiveETools.Mapping;

/// <summary>An action of 5e-SRD-Monsters.json.</summary>
internal sealed class SrdMonsterAction
{
    [JsonProperty("name")]
    public string? Name { get; init; }

    [JsonProperty("desc")]
    public string? Description { get; init; }

    [JsonProperty("attack_bonus")]
    public short AttackBonus { get; init; }

    [JsonProperty("damage_dice")]
    public string? DamageDice { get; init; }

    [JsonProperty("damage_bonus")]
    public short DamageBonus { get; init; }
}
