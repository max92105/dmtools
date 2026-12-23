namespace DMTools.Domain.Monsters;

/// <summary>The senses a stat block lists.</summary>
public static class SenseTypes
{
    public const string Blindsight = "Blindsight";
    public const string Darkvision = "Darkvision";
    public const string Tremorsense = "Tremorsense";
    public const string Truesight = "Truesight";
    public const string PassivePerception = "Passive Perception";

    public static readonly IReadOnlyList<string> All = [Blindsight, Darkvision, Tremorsense, Truesight, PassivePerception];
}
