namespace DMTools.Presentation.Races;

/// <summary>A race a trait can belong to, in the trait editor: the common traits (an empty id), or a race.</summary>
/// <param name="Id">The race's id; <see cref="Guid.Empty"/> for the common traits.</param>
/// <param name="Name">"Elf", or "Common (all races)".</param>
public sealed record RaceChoice(Guid Id, string Name)
{
    public static readonly RaceChoice Common = new(Guid.Empty, "Common (all races)");

    public override string ToString() => Name;
}
