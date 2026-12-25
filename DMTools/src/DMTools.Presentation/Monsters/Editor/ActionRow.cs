using CommunityToolkit.Mvvm.ComponentModel;
using DMTools.Core.Monsters;
using DMTools.Domain.Monsters;
using DMTools.Presentation.Editing;

namespace DMTools.Presentation.Monsters.Editor;

/// <summary>
/// An action, bonus action, reaction, legendary action or lair action. Its attack bonus comes from its ability and the
/// monster's proficiency, unless it is typed in (<see cref="OverrideAttackBonus"/>).
/// </summary>
public sealed partial class ActionRow : PartRow<MonsterAction>
{
    private readonly Func<string, int?> _attackBonusFor;

    /// <param name="loaded">The action loaded (or a new one).</param>
    /// <param name="attackBonusFor">The attack bonus of an ability ("STR"), from the monster as edited; null for none.</param>
    public ActionRow(MonsterAction loaded, Func<string, int?> attackBonusFor)
        : base(loaded)
    {
        _attackBonusFor = attackBonusFor;
        Name = loaded.Name;
        Description = loaded.Description;
        IsBonus = loaded.IsBonus;
        IsReaction = loaded.IsReaction;
        IsLegendary = loaded.IsLegendary;
        IsLair = loaded.IsLair;
        Range = loaded.Range;
        AttackAbility = loaded.AttackAbility;

        // Turning the override on copies the ability's bonus: the bonus loaded is set after it.
        OverrideAttackBonus = loaded.OverrideAttackBonus;
        AttackBonus = loaded.AttackBonus;
        DamageDice = loaded.DamageDice;
        DamageBonus = loaded.DamageBonus;
        DamageType = loaded.DamageType;
    }

    [ObservableProperty]
    public partial string Name { get; set; }

    [ObservableProperty]
    public partial string Description { get; set; }

    // The four kinds are separate flags in the data (an action can have more than one): kept as they are.
    [ObservableProperty]
    public partial bool IsBonus { get; set; }

    [ObservableProperty]
    public partial bool IsReaction { get; set; }

    [ObservableProperty]
    public partial bool IsLegendary { get; set; }

    [ObservableProperty]
    public partial bool IsLair { get; set; }

    /// <summary>"Melee (5 ft.)"; empty for an action that is not an attack.</summary>
    [ObservableProperty]
    public partial string Range { get; set; }

    /// <summary>"STR", "DEX"...; empty for none.</summary>
    [ObservableProperty]
    public partial string AttackAbility { get; set; }

    [ObservableProperty]
    public partial int AttackBonus { get; set; }

    [ObservableProperty]
    public partial bool OverrideAttackBonus { get; set; }

    /// <summary>"2d6".</summary>
    [ObservableProperty]
    public partial string DamageDice { get; set; }

    [ObservableProperty]
    public partial int DamageBonus { get; set; }

    [ObservableProperty]
    public partial string DamageType { get; set; }

    /// <summary>A bonus typed in starts from the one the ability gives.</summary>
    partial void OnOverrideAttackBonusChanged(bool value)
    {
        if (value && _attackBonusFor(AttackAbility) is { } fromAbility)
        {
            AttackBonus = fromAbility;
        }
    }

    /// <summary>The bonus the action attacks with: the one typed in, or the one of its ability.</summary>
    public int EffectiveAttackBonus => OverrideAttackBonus ? AttackBonus : _attackBonusFor(AttackAbility) ?? AttackBonus;

    /// <summary>Takes every field of the action (one of the library applied to the monster).</summary>
    public void TakeFrom(MonsterAction action)
    {
        ArgumentNullException.ThrowIfNull(action);
        Name = action.Name;
        Description = action.Description;
        IsBonus = action.IsBonus;
        IsReaction = action.IsReaction;
        IsLegendary = action.IsLegendary;
        IsLair = action.IsLair;
        Range = action.Range;
        AttackAbility = action.AttackAbility;
        OverrideAttackBonus = action.OverrideAttackBonus;
        AttackBonus = action.AttackBonus;
        DamageDice = action.DamageDice;
        DamageBonus = action.DamageBonus;
        DamageType = action.DamageType;
    }

    /// <summary>What "Generate" writes the description from.</summary>
    public ActionFacts FactsFor(string monster) => new(Name, Range, DamageType, DamageDice, DamageBonus, EffectiveAttackBonus, monster);

    public static ActionRow New(Func<string, int?> attackBonusFor) => new(new MonsterAction(), attackBonusFor);

    protected override void WriteTo(MonsterAction part)
    {
        part.Name = Name.Trim();
        part.Description = Description.Trim();
        part.IsBonus = IsBonus;
        part.IsReaction = IsReaction;
        part.IsLegendary = IsLegendary;
        part.IsLair = IsLair;
        part.Range = Range.Trim();
        part.AttackAbility = Choices.Matching(AttackAbility.Trim(), Abilities.All.Select(ability => ability.Abbreviation));
        part.OverrideAttackBonus = OverrideAttackBonus;
        part.AttackBonus = EffectiveAttackBonus;
        part.DamageDice = DamageDice.Trim();
        part.DamageBonus = DamageBonus;
        part.DamageType = DamageType.Trim();
    }
}
