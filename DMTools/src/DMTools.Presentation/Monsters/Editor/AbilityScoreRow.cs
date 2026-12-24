using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using DMTools.Domain.Monsters;
using DMTools.Domain.Rules;

namespace DMTools.Presentation.Monsters.Editor;

/// <summary>One of the six ability scores, with its saving throw (0: not listed in the stat block).</summary>
public sealed partial class AbilityScoreRow : PartRow<AbilityScore>
{
    private readonly Func<int> _proficiencyBonus;

    /// <param name="loaded">The score loaded (or a new one).</param>
    /// <param name="ability">Its ability.</param>
    /// <param name="proficiencyBonus">The monster's proficiency bonus, as edited.</param>
    public AbilityScoreRow(AbilityScore loaded, Ability ability, Func<int> proficiencyBonus)
        : base(loaded)
    {
        Ability = ability;
        _proficiencyBonus = proficiencyBonus;
        Score = loaded.Score;
        SavingThrowBonus = loaded.SavingThrowBonus;
    }

    public Ability Ability { get; }

    [ObservableProperty]
    public partial int Score { get; set; }

    [ObservableProperty]
    public partial int SavingThrowBonus { get; set; }

    /// <summary>Fills the saving throw of a proficient monster: the modifier plus the proficiency bonus.</summary>
    [RelayCommand]
    private void MakeProficient() => SavingThrowBonus = MonsterBonuses.Proficient(Score, _proficiencyBonus());

    protected override void WriteTo(AbilityScore part)
    {
        part.AbilityId = Ability.Id;
        part.Score = Score;
        part.SavingThrowBonus = SavingThrowBonus;
    }
}
