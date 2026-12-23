namespace DMTools.Domain.Monsters;

/// <summary>The kinds of speed a monster can have.</summary>
public static class SpeedTypes
{
    public const string Walk = "Walk";
    public const string Fly = "Fly";
    public const string Swim = "Swim";
    public const string Climb = "Climb";
    public const string Burrow = "Burrow";
    public const string Hover = "Hover";

    public static readonly IReadOnlyList<string> All = [Walk, Fly, Swim, Climb, Burrow, Hover];
}
