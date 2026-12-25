using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using DMTools.Domain.Monsters;
using DMTools.Domain.Rules;

namespace DMTools.Presentation.Monsters;

/// <summary>A monster in the Monster Manager: its name, a one-line summary, and its tick (to export it).</summary>
public sealed partial class MonsterRow : ObservableObject
{
    private const string Separator = " · ";
    private readonly Action<Guid, bool> _onTicked;

    /// <param name="monster">The monster.</param>
    /// <param name="isTicked">Whether it is ticked now.</param>
    /// <param name="onTicked">Told when its tick changes (the page keeps the ticks by monster).</param>
    public MonsterRow(Monster monster, bool isTicked, Action<Guid, bool> onTicked)
    {
        ArgumentNullException.ThrowIfNull(monster);
        Id = monster.Id;
        Name = monster.Name;
        Summary = SummaryOf(monster);
        _onTicked = onTicked;
        IsTicked = isTicked;
    }

    public Guid Id { get; }

    public string Name { get; }

    /// <summary>"Small Humanoid (goblinoid) · CR 1/4 · HP 7 · AC 15 · MM".</summary>
    public string Summary { get; }

    [ObservableProperty]
    public partial bool IsTicked { get; set; }

    public static string SummaryOf(Monster monster)
    {
        ArgumentNullException.ThrowIfNull(monster);
        string kind = (monster.Size + " " + monster.Type).Trim() + (monster.Subtype.Length > 0 ? $" ({monster.Subtype})" : "");
        string[] parts =
        [
            kind.Trim(),
            "CR " + ChallengeRatings.Fraction(monster.ChallengeRating),
            "HP " + monster.HitPoints.ToString(CultureInfo.InvariantCulture),
            "AC " + monster.ArmorClass.ToString(CultureInfo.InvariantCulture),
            monster.Source,
        ];
        return string.Join(Separator, parts.Where(part => part.Length > 0));
    }

    partial void OnIsTickedChanged(bool value) => _onTicked?.Invoke(Id, value);
}
