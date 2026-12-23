namespace DMTools.Domain.Monsters;

/// <summary>A skill listed in a monster's stat block, with its bonus.</summary>
public sealed class MonsterSkill : IMonsterPart
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid MonsterId { get; set; }

    /// <summary>The skill: one of <see cref="Skills.All"/>.</summary>
    public Guid SkillId { get; set; }

    /// <summary>The bonus shown in the stat block ("Perception +5"); 0 when the skill is not listed.</summary>
    public int Bonus { get; set; }
}
