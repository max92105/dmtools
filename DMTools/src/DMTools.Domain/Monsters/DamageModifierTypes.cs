namespace DMTools.Domain.Monsters;

/// <summary>What a <see cref="DamageModifier"/> does to a damage type.</summary>
public static class DamageModifierTypes
{
    public const string Vulnerability = "Vulnerability";
    public const string Resistance = "Resistance";
    public const string Immunity = "Immunity";

    public static readonly IReadOnlyList<string> All = [Vulnerability, Resistance, Immunity];
}
