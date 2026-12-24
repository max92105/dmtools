namespace DMTools.Core.Loot;

/// <summary>Dice rolled with <see cref="Random"/>.</summary>
/// <param name="random">The source of randomness: <see cref="Random.Shared"/>, or a seeded one to replay rolls.</param>
public sealed class RandomDiceRoller(Random random) : IDiceRoller
{
    public RandomDiceRoller()
        : this(Random.Shared)
    {
    }

    public int Roll(int faces) => random.Next(1, faces + 1);

    public int NextIndex(int count) => random.Next(count);

    public int NextSortKey() => random.Next();
}
