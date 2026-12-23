namespace DMTools.Domain.Monsters;

/// <summary>A part of a monster's stat block kept on its own (an ability score, a skill, an action...).</summary>
public interface IMonsterPart : IEntity
{
    /// <summary>The monster it belongs to.</summary>
    Guid MonsterId { get; set; }
}
