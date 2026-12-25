using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using DMTools.Core.Combat;
using DMTools.Domain.Combat;

namespace DMTools.Presentation.Combat;

/// <summary>
/// A combatant in the fight: its place, name, hit points, armor class, conditions and exhaustion, and the amount typed for
/// damage or healing. Its initiative and name are committed by the view (Enter, or leaving the box), so the order does not
/// move while a number is typed.
/// </summary>
public sealed partial class CombatantRow : ObservableObject
{
    public CombatantRow(InitiativeEntry entry)
    {
        ArgumentNullException.ThrowIfNull(entry);
        Entry = entry;
        AmountText = "";
    }

    public InitiativeEntry Entry { get; private set; }

    public string Name => Entry.Name;

    public string InitiativeText => Entry.Initiative.ToString(CultureInfo.InvariantCulture);

    public bool IsCurrentTurn => Entry.IsCurrentTurn;

    public bool IsCharacter => Entry.MonsterId == Guid.Empty;

    public bool IsMonster => !IsCharacter;

    /// <summary>"Wave 2" for a monster; empty for a character.</summary>
    public string WaveText => IsCharacter ? "" : "Wave " + Entry.Wave.ToString(CultureInfo.InvariantCulture);

    public string WaveColor => Entry.WaveColor;

    /// <summary>"7 / 12".</summary>
    public string HitPointsText => $"{Entry.HitPoints} / {Entry.MaxHitPoints}";

    /// <summary>0 to 1: how much of its max is left (1 without a max).</summary>
    public double HitPointsFraction => Entry.MaxHitPoints > 0 ? Math.Clamp((double)Entry.HitPoints / Entry.MaxHitPoints, 0, 1) : 1;

    public int ArmorClass => Entry.ArmorClass;

    /// <summary>The conditions it has, in the rules' order (a click on one removes it).</summary>
    public IReadOnlyList<ConditionChip> ConditionChips => [.. Conditions.Of(Entry).Select(condition => new ConditionChip(this, condition))];

    /// <summary>"Exhaustion 2"; empty at 0.</summary>
    public string ExhaustionText => Entry.ExhaustionLevel > 0 ? "Exhaustion " + Entry.ExhaustionLevel.ToString(CultureInfo.InvariantCulture) : "";

    /// <summary>The damage or healing typed (empty at first), applied by DMG or HEAL.</summary>
    [ObservableProperty]
    public partial string AmountText { get; set; }

    /// <summary>The amount typed as a number: 0 when it is not one.</summary>
    public int AmountValue =>
        int.TryParse(AmountText.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out int amount) ? Math.Max(0, amount) : 0;

    /// <summary>Shows the combatant as it is now (after the fight changed it, or Undo put back a copy of it).</summary>
    public void Show(InitiativeEntry entry)
    {
        ArgumentNullException.ThrowIfNull(entry);
        Entry = entry;
        OnPropertyChanged(string.Empty);
    }
}

/// <summary>A condition shown on a combatant; a click removes it.</summary>
public sealed record ConditionChip(CombatantRow Row, string Condition);
