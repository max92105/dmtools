using DMTools.Domain.Monsters;
using DMTools.Presentation.Monsters;

namespace DMTools.Presentation.Encounters;

/// <summary>A monster the Encounter Builder can add: its name and a one-line summary.</summary>
public sealed record MonsterChoice(Guid Id, string Name, string Summary)
{
    public static MonsterChoice From(Monster monster)
    {
        ArgumentNullException.ThrowIfNull(monster);
        return new MonsterChoice(monster.Id, monster.Name, MonsterRow.SummaryOf(monster));
    }
}
