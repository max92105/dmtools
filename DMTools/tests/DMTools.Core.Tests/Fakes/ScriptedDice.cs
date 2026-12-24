using DMTools.Core.Loot;

namespace DMTools.Core.Tests.Fakes;

/// <summary>Dice that give the values a test lists, in order; sort keys count up unless listed.</summary>
internal sealed class ScriptedDice(params int[] rolls) : IDiceRoller
{
    private readonly Queue<int> _rolls = new(rolls);
    private readonly Queue<int> _indexes = new();
    private readonly Queue<int> _sortKeys = new();
    private int _nextSortKey;

    public ScriptedDice ThenIndexes(params int[] indexes)
    {
        foreach (int index in indexes)
        {
            _indexes.Enqueue(index);
        }

        return this;
    }

    public ScriptedDice ThenSortKeys(params int[] keys)
    {
        foreach (int key in keys)
        {
            _sortKeys.Enqueue(key);
        }

        return this;
    }

    public int Roll(int faces)
    {
        int value = _rolls.Dequeue();
        return value >= 1 && value <= faces ? value : throw new InvalidOperationException($"A d{faces} cannot roll {value}.");
    }

    public int NextIndex(int count) => _indexes.Count > 0 ? _indexes.Dequeue() : 0;

    public int NextSortKey() => _sortKeys.Count > 0 ? _sortKeys.Dequeue() : _nextSortKey++;
}
