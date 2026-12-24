using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using DMTools.Domain.Monsters;
using DMTools.Domain.Rules;

namespace DMTools.Presentation.Monsters.Editor;

/// <summary>One of the 18 skills, with its bonus (0: not listed in the stat block).</summary>
public sealed partial class SkillRow : PartRow<MonsterSkill>
{
    private readonly Func<Ability, int> _scoreOf;
    private readonly Func<int> _proficiencyBonus;
    private readonly int _loadedBonus;

    /// <param name="loaded">The skill loaded, or null when the monster has none for this skill.</param>
    /// <param name="skill">The skill.</param>
    /// <param name="scoreOf">The monster's score in an ability, as edited.</param>
    /// <param name="proficiencyBonus">The monster's proficiency bonus, as edited.</param>
    public SkillRow(MonsterSkill? loaded, Skill skill, Func<Ability, int> scoreOf, Func<int> proficiencyBonus)
        : base(loaded ?? new MonsterSkill { SkillId = skill.Id })
    {
        Skill = skill;
        WasLoaded = loaded is not null;
        _scoreOf = scoreOf;
        _proficiencyBonus = proficiencyBonus;
        _loadedBonus = loaded?.Bonus ?? 0;
        Bonus = _loadedBonus;
    }

    public Skill Skill { get; }

    /// <summary>The monster had a record for this skill.</summary>
    public bool WasLoaded { get; }

    [ObservableProperty]
    public partial int Bonus { get; set; }

    /// <summary>
    /// Whether the skill is saved: it has a bonus, or it was there with 0 and was not touched (old data). A bonus set to 0
    /// takes the skill out of the stat block, as the editor says.
    /// </summary>
    public bool IsKept => Bonus != 0 || (WasLoaded && _loadedBonus == 0);

    /// <summary>Fills the bonus of a proficient monster: the ability's modifier plus the proficiency bonus.</summary>
    [RelayCommand]
    private void MakeProficient() => Bonus = MonsterBonuses.Proficient(_scoreOf(Skill.Ability), _proficiencyBonus());

    protected override void WriteTo(MonsterSkill part)
    {
        part.SkillId = Skill.Id;
        part.Bonus = Bonus;
    }
}
