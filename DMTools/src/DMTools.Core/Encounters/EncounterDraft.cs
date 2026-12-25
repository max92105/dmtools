using DMTools.Domain.Encounters;

namespace DMTools.Core.Encounters;

/// <summary>
/// An encounter being built, as 1.x's Encounter Builder: a name and lines, one per monster (adding a monster already
/// there adds to its quantity). It knows the encounter it was loaded from or last saved as, to replace it, and whether
/// it changed since (a monster's name refreshed is not a change).
/// </summary>
public sealed class EncounterDraft
{
    /// <summary>The most of one monster a line holds (1.x had no limit).</summary>
    public const int MaxQuantity = 999;

    /// <summary>The name of a line whose monster was deleted and whose name was not kept.</summary>
    public const string UnknownMonster = "Unknown monster";

    private readonly List<EncounterLine> _lines;
    private string _savedName;
    private List<(Guid MonsterId, int Quantity)> _savedLines;

    private EncounterDraft(Guid? encounterId, string name, IEnumerable<EncounterLine> lines)
    {
        EncounterId = encounterId;
        Name = name;
        _lines = [.. lines];
        _savedName = name;
        _savedLines = Snapshot();
    }

    /// <summary>The encounter it replaces when saved; null for a new one.</summary>
    public Guid? EncounterId { get; private set; }

    public string Name { get; set; }

    /// <summary>In the order they were added (a loaded encounter's in its saved order).</summary>
    public IReadOnlyList<EncounterLine> Lines => _lines;

    /// <summary>Whether its name or lines differ from the encounter loaded or last saved (or, new, from empty).</summary>
    public bool IsChanged => Name.Trim() != _savedName.Trim() || !Snapshot().SequenceEqual(_savedLines);

    /// <summary>Nothing in it: no name, no line.</summary>
    public bool IsEmpty => Name.Trim().Length == 0 && _lines.Count == 0;

    public static EncounterDraft New() => new(null, "", []);

    /// <summary>A saved encounter, its lines in their saved order (entries saved before the order was kept: by name).</summary>
    public static EncounterDraft From(Encounter encounter, IEnumerable<EncounterEntry> entries)
    {
        ArgumentNullException.ThrowIfNull(encounter);
        ArgumentNullException.ThrowIfNull(entries);
        IEnumerable<EncounterLine> lines = entries
            .OrderBy(entry => entry.SortOrder)
            .ThenBy(entry => entry.MonsterName, StringComparer.OrdinalIgnoreCase)
            .Select(entry => new EncounterLine(entry.MonsterId, NameOrUnknown(entry.MonsterName), Math.Max(1, entry.Quantity)));
        return new EncounterDraft(encounter.Id, encounter.Name, lines);
    }

    /// <summary>Adds the monster, or adds to its line.</summary>
    /// <returns>Whether the quantity had to stop at <see cref="MaxQuantity"/>.</returns>
    public bool Add(Guid monsterId, string monsterName, int quantity)
    {
        int index = IndexOf(monsterId);
        int wanted = (index < 0 ? 0 : _lines[index].Quantity) + Math.Max(1, quantity);
        int kept = Math.Min(wanted, MaxQuantity);
        if (index < 0)
        {
            _lines.Add(new EncounterLine(monsterId, NameOrUnknown(monsterName), kept));
        }
        else
        {
            _lines[index] = _lines[index] with { Quantity = kept };
        }

        return kept < wanted;
    }

    /// <summary>A line's quantity, from 1 to <see cref="MaxQuantity"/>.</summary>
    public void SetQuantity(Guid monsterId, int quantity)
    {
        int index = IndexOf(monsterId);
        if (index >= 0)
        {
            _lines[index] = _lines[index] with { Quantity = Math.Clamp(quantity, 1, MaxQuantity) };
        }
    }

    public void Remove(Guid monsterId) => _lines.RemoveAll(line => line.MonsterId == monsterId);

    /// <summary>Shows each monster's current name (a monster renamed since); not a change.</summary>
    public void RefreshNames(Func<Guid, string?> currentName)
    {
        ArgumentNullException.ThrowIfNull(currentName);
        for (int index = 0; index < _lines.Count; index++)
        {
            if (currentName(_lines[index].MonsterId) is { Length: > 0 } name)
            {
                _lines[index] = _lines[index] with { MonsterName = name };
            }
        }
    }

    /// <summary>
    /// The encounter and its entries to save, in their order: the one loaded replaced, or a new one (always when
    /// <paramref name="asNew"/>). The draft then counts as saved, as that encounter.
    /// </summary>
    public (Encounter Encounter, IReadOnlyList<EncounterEntry> Entries) Save(bool asNew)
    {
        var encounter = new Encounter { Name = Name.Trim() };
        if (!asNew && EncounterId is { } id)
        {
            encounter.Id = id;
        }

        List<EncounterEntry> entries =
        [
            .. _lines.Select((line, order) => new EncounterEntry
            {
                EncounterId = encounter.Id,
                MonsterId = line.MonsterId,
                MonsterName = line.MonsterName,
                Quantity = line.Quantity,
                SortOrder = order,
            }),
        ];
        EncounterId = encounter.Id;
        Name = encounter.Name;
        _savedName = encounter.Name;
        _savedLines = Snapshot();
        return (encounter, entries);
    }

    private int IndexOf(Guid monsterId) => _lines.FindIndex(line => line.MonsterId == monsterId);

    private List<(Guid MonsterId, int Quantity)> Snapshot() => [.. _lines.Select(line => (line.MonsterId, line.Quantity))];

    private static string NameOrUnknown(string? name) => string.IsNullOrWhiteSpace(name) ? UnknownMonster : name.Trim();
}
