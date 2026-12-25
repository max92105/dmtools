using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;
using DMTools.Core.Loot;
using DMTools.Domain;
using DMTools.Domain.Characters;
using DMTools.Domain.Combat;

namespace DMTools.Core.Combat;

/// <summary>
/// The fight in progress, as DM Tools 1.x's Initiative Manager runs it: combatants by initiative (ties in their order of
/// arrival), monsters and characters joining, the turn moving round, rerolls, damage and healing (a monster at 0 HP
/// leaves the fight), conditions and exhaustion. Its numbers stay within <see cref="WholeNumbers"/>.
/// </summary>
public sealed partial class InitiativeTracker
{
    /// <summary>The wave colour of a character, as 1.x.</summary>
    public const string CharacterColor = "#6699FF";

    /// <summary>How many changes Undo can take back.</summary>
    public const int UndoDepth = 30;

    private readonly IDiceRoller _dice;
    private readonly LinkedList<(List<InitiativeEntry> Entries, string Text)> _undo = new();
    private List<InitiativeEntry> _entries;

    /// <param name="entries">The fight saved (at most one keeps the turn: the first in order).</param>
    /// <param name="dice">Rolls the initiatives.</param>
    public InitiativeTracker(IEnumerable<InitiativeEntry> entries, IDiceRoller dice)
    {
        _dice = dice;
        _entries = InOrder(entries);
        foreach (InitiativeEntry extraTurn in _entries.Where(entry => entry.IsCurrentTurn).Skip(1))
        {
            extraTurn.IsCurrentTurn = false;
        }
    }

    /// <summary>Whether there is a change to take back.</summary>
    public bool CanUndo => _undo.Count > 0;

    /// <summary>Highest initiative first, ties in their order of arrival.</summary>
    public IReadOnlyList<InitiativeEntry> Entries => _entries;

    /// <summary>The combatant whose turn it is; null before the first turn.</summary>
    public InitiativeEntry? Current => _entries.FirstOrDefault(entry => entry.IsCurrentTurn);

    /// <summary>
    /// Adds the monsters, each with d20 + its Dexterity modifier, named "3 - Goblin" (the count of monsters in the fight),
    /// or with the name given ("Guard 3" when several).
    /// </summary>
    public IReadOnlyList<InitiativeEntry> AddMonsters(MonsterArrival arrival)
    {
        ArgumentNullException.ThrowIfNull(arrival);
        List<InitiativeEntry> added = [];
        for (int count = 0; count < Math.Max(1, arrival.Quantity); count++)
        {
            int number = NextCreatureNumber();
            var entry = new InitiativeEntry
            {
                MonsterId = arrival.MonsterId,
                Name = NameOf(arrival, number),
                DexterityModifier = Fit(arrival.DexterityModifier),
                Initiative = Roll(arrival.DexterityModifier),
                ArmorClass = Fit(arrival.ArmorClass),
                HitPoints = Fit(Math.Max(0, arrival.HitPoints)),
                MaxHitPoints = Fit(Math.Max(0, arrival.HitPoints)),
                Wave = Fit(Math.Max(1, arrival.Wave)),
                WaveColor = arrival.WaveColor,
                ConditionImmunities = arrival.ConditionImmunities,
            };
            Arrive(entry);
            added.Add(entry);
        }

        Reorder();
        return added;
    }

    /// <summary>Adds a character with the initiative given (its bonus breaks ties on a reroll), its max HP and armor class.</summary>
    public InitiativeEntry AddCharacter(PlayerCharacter character, int initiative)
    {
        ArgumentNullException.ThrowIfNull(character);
        var entry = new InitiativeEntry
        {
            PlayerCharacterId = character.Id,
            Name = character.Name,
            DexterityModifier = Fit(character.InitiativeBonus),
            Initiative = Fit(initiative),
            ArmorClass = Fit(character.ArmorClass),
            HitPoints = Fit(Math.Max(0, character.MaxHp)),
            MaxHitPoints = Fit(Math.Max(0, character.MaxHp)),
            Wave = 0,
            WaveColor = CharacterColor,
        };
        Arrive(entry);
        Reorder();
        return entry;
    }

    /// <summary>d20 + the bonus, as a character's initiative is rolled.</summary>
    public int RollInitiative(int bonus) => Roll(bonus);

    /// <summary>Removes the combatant; when it was its turn, the turn passes to the next one.</summary>
    public void Remove(InitiativeEntry entry)
    {
        int index = _entries.IndexOf(entry);
        if (index < 0)
        {
            return;
        }

        _entries.RemoveAt(index);
        if (entry.IsCurrentTurn && _entries.Count > 0)
        {
            entry.IsCurrentTurn = false;
            _entries[index % _entries.Count].IsCurrentTurn = true;
        }
    }

    /// <summary>Moves the turn by one, forward or back, round the end; the first turn goes to the top of the order.</summary>
    /// <returns>The combatant whose turn it is now; null when there is none.</returns>
    public InitiativeEntry? MoveTurn(int direction)
    {
        if (_entries.Count == 0)
        {
            return null;
        }

        InitiativeEntry? current = Current;
        InitiativeEntry next = current is null
            ? _entries[0]
            : _entries[(_entries.IndexOf(current) + Math.Sign(direction) + _entries.Count) % _entries.Count];
        current?.IsCurrentTurn = false;
        next.IsCurrentTurn = true;
        return next;
    }

    /// <summary>A new initiative typed in (or − / +): the combatant takes its place, after those it now ties with.</summary>
    public void SetInitiative(InitiativeEntry entry, int initiative)
    {
        ArgumentNullException.ThrowIfNull(entry);
        if (Fit(initiative) == entry.Initiative)
        {
            return;
        }

        entry.Initiative = Fit(initiative);
        entry.TieBreaker = NextTieBreaker(entry.Initiative, entry);
        Reorder();
    }

    /// <summary>Rolls the combatant's initiative again.</summary>
    public void Reroll(InitiativeEntry entry)
    {
        ArgumentNullException.ThrowIfNull(entry);
        SetInitiative(entry, Roll(entry.DexterityModifier));
    }

    public void RerollMonsters() => RerollWhere(entry => entry.MonsterId != Guid.Empty);

    public void RerollCharacters() => RerollWhere(entry => entry.MonsterId == Guid.Empty);

    public void RerollAll() => RerollWhere(_ => true);

    /// <summary>Takes hit points away, down to 0; a monster at 0 leaves the fight.</summary>
    /// <returns>Whether the combatant left the fight.</returns>
    public bool Damage(InitiativeEntry entry, int amount)
    {
        ArgumentNullException.ThrowIfNull(entry);
        entry.HitPoints = Math.Max(0, entry.HitPoints - Math.Max(0, amount));
        if (entry.HitPoints > 0 || entry.MonsterId == Guid.Empty)
        {
            return false;
        }

        Remove(entry);
        return true;
    }

    /// <summary>Gives hit points back, up to the max (without a max, up to the 16-bit limit).</summary>
    public static void Heal(InitiativeEntry entry, int amount)
    {
        ArgumentNullException.ThrowIfNull(entry);
        int most = entry.MaxHitPoints > 0 ? entry.MaxHitPoints : WholeNumbers.Max;
        entry.HitPoints = (int)Math.Min(most, (long)entry.HitPoints + Math.Max(0, amount));
    }

    /// <summary>Exhaustion from 0 to 6.</summary>
    public static void SetExhaustion(InitiativeEntry entry, int level)
    {
        ArgumentNullException.ThrowIfNull(entry);
        entry.ExhaustionLevel = Math.Clamp(level, 0, InitiativeEntry.MaxExhaustionLevel);
    }

    /// <summary>Ends the fight: every combatant leaves.</summary>
    public void Clear() => _entries.Clear();

    /// <summary>Keeps the fight as it is now, for <see cref="Undo"/>: called before each change.</summary>
    public void Remember()
    {
        string text = TextOf(_entries);
        _undo.AddLast((CopyOf(text), text));
        if (_undo.Count > UndoDepth)
        {
            _undo.RemoveFirst();
        }
    }

    /// <summary>Forgets the fight last remembered when nothing changed since (Next on an empty fight, no damage typed).</summary>
    /// <returns>Whether the fight changed since it was remembered.</returns>
    public bool KeepIfChanged()
    {
        if (_undo.Last is { } last && last.Value.Text == TextOf(_entries))
        {
            _undo.RemoveLast();
            return false;
        }

        return true;
    }

    /// <summary>Puts the fight back as it was before the last change remembered.</summary>
    public void Undo()
    {
        if (_undo.Last is { } last)
        {
            _undo.RemoveLast();
            _entries = last.Value.Entries;
        }
    }

    /// <summary>A character edited: its entries in the fight take its name, armor class, max HP (HP kept within it) and bonus.</summary>
    public void UpdateCharacter(PlayerCharacter character)
    {
        ArgumentNullException.ThrowIfNull(character);
        foreach (InitiativeEntry entry in _entries.Where(entry => entry.PlayerCharacterId == character.Id))
        {
            entry.Name = character.Name;
            entry.ArmorClass = Fit(character.ArmorClass);
            entry.MaxHitPoints = Fit(Math.Max(0, character.MaxHp));
            entry.HitPoints = Math.Min(entry.HitPoints, entry.MaxHitPoints);
            entry.DexterityModifier = Fit(character.InitiativeBonus);
        }
    }

    /// <summary>Whether the character is in the fight.</summary>
    public bool Has(PlayerCharacter character) => _entries.Any(entry => entry.PlayerCharacterId == character?.Id);

    /// <summary>The highest wave of monsters in the fight; 0 when there is none.</summary>
    public int HighestWave => _entries.Where(entry => entry.MonsterId != Guid.Empty).Select(entry => entry.Wave).DefaultIfEmpty(0).Max();

    /// <summary>The number within <see cref="WholeNumbers"/>.</summary>
    public static int Fit(int number) => Math.Clamp(number, WholeNumbers.Min, WholeNumbers.Max);

    private static string NameOf(MonsterArrival arrival, int number)
    {
        string name = arrival.NameOverride.Trim();
        if (name.Length == 0)
        {
            return $"{number} - {arrival.MonsterName}";
        }

        return arrival.Quantity > 1 ? $"{name} {number}" : name;
    }

    private int Roll(int bonus) => Fit(_dice.Roll(20) + bonus);

    /// <summary>The highest number a monster's name carries ("3 - Goblin", "Guard 3"), or the count of monsters, + 1.</summary>
    private int NextCreatureNumber()
    {
        List<InitiativeEntry> monsters = [.. _entries.Where(entry => entry.MonsterId != Guid.Empty)];
        int highest = monsters.Select(entry => NumberIn(entry.Name)).DefaultIfEmpty(0).Max();
        return Math.Max(highest, monsters.Count) + 1;
    }

    private static int NumberIn(string name)
    {
        Match number = CreatureNumber().Match(name ?? "");
        string digits = number.Groups["leading"].Success ? number.Groups["leading"].Value : number.Groups["trailing"].Value;
        return int.TryParse(digits, NumberStyles.None, CultureInfo.InvariantCulture, out int value) ? value : 0;
    }

    [GeneratedRegex(@"^(?<leading>\d{1,5}) - |\s(?<trailing>\d{1,5})$")]
    private static partial Regex CreatureNumber();

    private static string TextOf(List<InitiativeEntry> entries) => JsonSerializer.Serialize(entries);

    private static List<InitiativeEntry> CopyOf(string text) => JsonSerializer.Deserialize<List<InitiativeEntry>>(text)!;

    private void Arrive(InitiativeEntry entry)
    {
        entry.TieBreaker = NextTieBreaker(entry.Initiative, entry);
        _entries.Add(entry);
    }

    private int NextTieBreaker(int initiative, InitiativeEntry entry) =>
        _entries.Where(other => other != entry && other.Initiative == initiative).Select(other => other.TieBreaker + 1).DefaultIfEmpty(0).Max();

    private void RerollWhere(Func<InitiativeEntry, bool> rolls)
    {
        foreach (InitiativeEntry entry in _entries.Where(rolls))
        {
            entry.Initiative = Roll(entry.DexterityModifier);
        }

        // Ties numbered again in the order they stand.
        foreach (IGrouping<int, InitiativeEntry> tie in _entries.GroupBy(entry => entry.Initiative))
        {
            int tieBreaker = 0;
            foreach (InitiativeEntry entry in tie)
            {
                entry.TieBreaker = tieBreaker++;
            }
        }

        Reorder();
    }

    private void Reorder() => _entries = InOrder(_entries);

    private static List<InitiativeEntry> InOrder(IEnumerable<InitiativeEntry> entries) =>
        [.. entries.OrderByDescending(entry => entry.Initiative).ThenBy(entry => entry.TieBreaker)];
}
