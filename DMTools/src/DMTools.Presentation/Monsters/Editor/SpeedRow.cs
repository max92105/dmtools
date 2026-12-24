using CommunityToolkit.Mvvm.ComponentModel;
using DMTools.Domain.Monsters;

namespace DMTools.Presentation.Monsters.Editor;

/// <summary>A speed: "fly 60 ft.".</summary>
public sealed partial class SpeedRow : PartRow<MonsterSpeed>
{
    public const int UsualFeet = 30;

    public SpeedRow(MonsterSpeed loaded)
        : base(loaded)
    {
        SpeedType = loaded.SpeedType;
        Value = loaded.Value;
    }

    /// <summary>Walk, Fly...: free text, <see cref="SpeedTypes"/> are suggested.</summary>
    [ObservableProperty]
    public partial string SpeedType { get; set; }

    /// <summary>In feet.</summary>
    [ObservableProperty]
    public partial int Value { get; set; }

    public static SpeedRow New() => new(new MonsterSpeed { SpeedType = SpeedTypes.Walk, Value = UsualFeet });

    protected override void WriteTo(MonsterSpeed part)
    {
        part.SpeedType = SpeedType.Trim();
        part.Value = Value;
    }
}
