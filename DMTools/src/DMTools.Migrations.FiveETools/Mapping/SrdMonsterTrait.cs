using Newtonsoft.Json;

namespace DMTools.Migrations.FiveETools.Mapping;

/// <summary>A special ability or a legendary action of 5e-SRD-Monsters.json.</summary>
internal sealed class SrdMonsterTrait
{
    [JsonProperty("name")]
    public string? Name { get; init; }

    [JsonProperty("desc")]
    public string? Description { get; init; }

    [JsonProperty("attack_bonus")]
    public short AttackBonus { get; init; }
}
