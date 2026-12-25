using DMTools.Core.Loot;

namespace DMTools.Presentation.Loot;

/// <summary>
/// The rolled loot and the roll log, kept while DM Tools is open (leaving the Loot Generator and coming back keeps them);
/// never saved. Identical results are merged; coins stay on top, platinum first.
/// </summary>
public sealed class LootSession
{
    private readonly List<KeptLoot> _loot = [];
    private readonly List<string> _logEntries = [];

    /// <summary>The loot or the log changed.</summary>
    public event EventHandler? Changed;

    public IReadOnlyList<KeptLoot> Loot => _loot;

    /// <summary>Every roll's lines, a blank line between two rolls.</summary>
    public string Log => string.Join(Environment.NewLine + Environment.NewLine, _logEntries);

    /// <summary>Adds rolled results: merged with an identical one, coins in pp, gp, ep, sp, cp order on top.</summary>
    public void Add(IEnumerable<RolledLoot> rolled)
    {
        ArgumentNullException.ThrowIfNull(rolled);
        Merge(rolled);
        Changed?.Invoke(this, EventArgs.Empty);
    }

    private void Merge(IEnumerable<RolledLoot> rolled)
    {
        foreach (RolledLoot loot in rolled.Where(loot => loot.Quantity > 0))
        {
            int same = _loot.FindIndex(kept => kept.IsSameAs(loot));
            if (same >= 0)
            {
                _loot[same] = _loot[same] with { Quantity = _loot[same].Quantity + loot.Quantity };
            }
            else if (loot.IsCoins())
            {
                int order = Coins.PositionOf(loot.Coin);
                _loot.Insert(_loot.Count(kept => kept.Loot.IsCoins() && Coins.PositionOf(kept.Loot.Coin) < order), new KeptLoot(loot, loot.Quantity));
            }
            else
            {
                _loot.Add(new KeptLoot(loot, loot.Quantity));
            }
        }
    }

    /// <summary>A roll: its lines in the log and its results in the loot, told once.</summary>
    public void Record(IReadOnlyCollection<string> log, IEnumerable<RolledLoot> rolled)
    {
        ArgumentNullException.ThrowIfNull(log);
        ArgumentNullException.ThrowIfNull(rolled);
        if (log.Count > 0)
        {
            _logEntries.Add(string.Join(Environment.NewLine, log));
        }

        Merge(rolled);
        Changed?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>Adds a roll's lines to the log.</summary>
    public void AppendLog(IReadOnlyCollection<string> lines)
    {
        ArgumentNullException.ThrowIfNull(lines);
        if (lines.Count > 0)
        {
            _logEntries.Add(string.Join(Environment.NewLine, lines));
            Changed?.Invoke(this, EventArgs.Empty);
        }
    }

    public void ClearLoot()
    {
        _loot.Clear();
        Changed?.Invoke(this, EventArgs.Empty);
    }

    public void ClearLog()
    {
        _logEntries.Clear();
        Changed?.Invoke(this, EventArgs.Empty);
    }
}
