using DMTools.Core.Monsters;

namespace DMTools.Presentation.Monsters.Library;

/// <summary>A choice of the library's ability list: an ability and its modifier ("DEX (+2)"), or none.</summary>
public sealed record AbilityItem(string Text, AbilityChoice? Choice)
{
    public const string KeepNumbersText = "Keep its numbers";

    public static AbilityItem KeepNumbers { get; } = new(KeepNumbersText, null);

    public static AbilityItem For(AbilityChoice choice)
    {
        ArgumentNullException.ThrowIfNull(choice);
        return new AbilityItem($"{choice.Ability} ({PartLibrary.WithSign(choice.Modifier)})", choice);
    }

    public override string ToString() => Text;
}
