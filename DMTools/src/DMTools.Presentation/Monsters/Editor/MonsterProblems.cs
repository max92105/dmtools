using DMTools.Core.Monsters;
using DMTools.Domain.Monsters;

namespace DMTools.Presentation.Monsters.Editor;

/// <summary>What stops a stat block from being saved.</summary>
public static class MonsterProblems
{
    public const string NoName = "Give the monster a name.";
    public const string NoArmorClass = "Give the monster an armor class.";

    public static IReadOnlyList<string> Of(MonsterStatBlock statBlock)
    {
        ArgumentNullException.ThrowIfNull(statBlock);
        List<string> problems = [];
        if (statBlock.Monster.Name.Length == 0)
        {
            problems.Add(NoName);
        }

        if (statBlock.ArmorClasses.Count == 0)
        {
            problems.Add(NoArmorClass);
        }

        problems.AddRange(DmTools1NumberLimits.Problems(statBlock));
        return problems;
    }
}
