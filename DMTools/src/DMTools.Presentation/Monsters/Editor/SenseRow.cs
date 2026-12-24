using CommunityToolkit.Mvvm.ComponentModel;
using DMTools.Domain.Monsters;

namespace DMTools.Presentation.Monsters.Editor;

/// <summary>A sense: "darkvision 60 ft.", "passive Perception 12".</summary>
public sealed partial class SenseRow : PartRow<MonsterSense>
{
    public const int UsualFeet = 60;

    public SenseRow(MonsterSense loaded)
        : base(loaded)
    {
        SenseType = loaded.SenseType;
        Value = loaded.Value;
    }

    /// <summary>Darkvision, Passive Perception...: free text, <see cref="SenseTypes"/> are suggested.</summary>
    [ObservableProperty]
    public partial string SenseType { get; set; }

    /// <summary>In feet, or the score of a passive Perception.</summary>
    [ObservableProperty]
    public partial int Value { get; set; }

    public static SenseRow New() => new(new MonsterSense { SenseType = SenseTypes.Darkvision, Value = UsualFeet });

    protected override void WriteTo(MonsterSense part)
    {
        part.SenseType = SenseType.Trim();
        part.Value = Value;
    }
}
