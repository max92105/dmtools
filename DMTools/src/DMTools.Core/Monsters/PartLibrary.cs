using System.Globalization;
using System.Text.RegularExpressions;
using DMTools.Domain.Monsters;

namespace DMTools.Core.Monsters;

/// <summary>
/// What the libraries of DM Tools 1.x write when an action or a trait of another monster is applied to one: its fields,
/// its text with the other monster's name replaced by this one's (as a whole word), and, when an ability is chosen, its
/// "DC n" and "+n to hit" computed with this monster's proficiency bonus and that ability's modifier.
/// </summary>
public static partial class PartLibrary
{
    /// <summary>The other monster's name, as a whole word and ignoring case, replaced by this monster's.</summary>
    public static string ReplaceMonsterName(string text, string sourceMonster, string monster)
    {
        ArgumentNullException.ThrowIfNull(text);
        return sourceMonster.Trim().Length == 0 || monster.Trim().Length == 0
            ? text
            : Regex.Replace(text, @"(?<!\w)" + Regex.Escape(sourceMonster.Trim()) + @"(?!\w)", _ => monster.Trim(), RegexOptions.IgnoreCase, TimeSpan.FromSeconds(1));
    }

    /// <summary>Every "DC n" and "+n to hit" of the text, with the numbers given.</summary>
    public static string Recalculate(string text, int saveDc, int attackBonus)
    {
        ArgumentNullException.ThrowIfNull(text);
        string withDc = SaveDc().Replace(text, "DC " + saveDc.ToString(CultureInfo.InvariantCulture));
        return ToHit().Replace(withDc, WithSign(attackBonus) + " to hit");
    }

    /// <summary>
    /// An action of the library applied: its fields copied, its name and text with the monster's name. With an ability
    /// chosen, the numbers of its text are computed with it, and the action uses it (its bonus worked out, not typed);
    /// without, its ability and bonus are copied as they were.
    /// </summary>
    public static MonsterAction ApplyAction(LibraryEntry<MonsterAction> entry, string monster, AbilityChoice? ability, int proficiencyBonus)
    {
        ArgumentNullException.ThrowIfNull(entry);
        MonsterAction source = entry.Part;
        var applied = new MonsterAction
        {
            Name = ReplaceMonsterName(source.Name, entry.MonsterName, monster),
            Description = ReplaceMonsterName(source.Description, entry.MonsterName, monster),
            Range = source.Range,
            DamageType = source.DamageType,
            DamageDice = source.DamageDice,
            DamageBonus = source.DamageBonus,
            IsLegendary = source.IsLegendary,
            IsBonus = source.IsBonus,
            IsReaction = source.IsReaction,
            IsLair = source.IsLair,
            AttackAbility = source.AttackAbility,
            OverrideAttackBonus = source.OverrideAttackBonus,
            AttackBonus = source.AttackBonus,
        };
        if (ability is not null)
        {
            int attackBonus = proficiencyBonus + ability.Modifier;
            applied.Description = Recalculate(applied.Description, 8 + attackBonus, attackBonus);
            applied.AttackAbility = ability.Ability;
            applied.OverrideAttackBonus = false;
            applied.AttackBonus = attackBonus;
        }

        return applied;
    }

    /// <summary>
    /// A trait of the library applied: its name as it is, its text with the monster's name. With an ability chosen, the
    /// numbers of its text are computed with it, and its attack bonus is the computed one when it has an attack (a bonus,
    /// or "+n to hit" in its text), else 0; without, its bonus is copied.
    /// </summary>
    public static MonsterTrait ApplyTrait(LibraryEntry<MonsterTrait> entry, string monster, AbilityChoice? ability, int proficiencyBonus)
    {
        ArgumentNullException.ThrowIfNull(entry);
        MonsterTrait source = entry.Part;
        var applied = new MonsterTrait
        {
            Name = source.Name,
            Description = ReplaceMonsterName(source.Description, entry.MonsterName, monster),
            AttackBonus = source.AttackBonus,
        };
        if (ability is not null)
        {
            int attackBonus = proficiencyBonus + ability.Modifier;
            bool hasAttack = source.AttackBonus != 0 || ToHit().IsMatch(source.Description);
            applied.Description = Recalculate(applied.Description, 8 + attackBonus, attackBonus);
            applied.AttackBonus = hasAttack ? attackBonus : 0;
        }

        return applied;
    }

    /// <summary>"+3", "-1".</summary>
    public static string WithSign(int number) => (number >= 0 ? "+" : "") + number.ToString(CultureInfo.InvariantCulture);

    [GeneratedRegex(@"\bDC\s+\d+", RegexOptions.IgnoreCase)]
    private static partial Regex SaveDc();

    [GeneratedRegex(@"\+\d+\s+to\s+hit", RegexOptions.IgnoreCase)]
    private static partial Regex ToHit();
}
