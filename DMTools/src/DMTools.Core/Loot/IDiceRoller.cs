namespace DMTools.Core.Loot;

/// <summary>
/// The randomness of DM Tools: dice and random picks. Each call is one draw of <see cref="System.Random"/>'s
/// (<see cref="RandomDiceRoller"/>), so a seeded roller replays the same results; tests script or seed it.
/// </summary>
public interface IDiceRoller
{
    /// <summary>One die: 1 to <paramref name="faces"/>.</summary>
    int Roll(int faces);

    /// <summary>A position in a list of <paramref name="count"/>: 0 to <paramref name="count"/> - 1.</summary>
    int NextIndex(int count);

    /// <summary>A random key, to shuffle a list by sorting it.</summary>
    int NextSortKey();
}
