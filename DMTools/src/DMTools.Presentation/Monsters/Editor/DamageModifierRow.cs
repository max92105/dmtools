using CommunityToolkit.Mvvm.ComponentModel;
using DMTools.Domain.Monsters;

namespace DMTools.Presentation.Monsters.Editor;

/// <summary>A damage vulnerability, resistance or immunity, with the table's dice pool for the first two.</summary>
public sealed partial class DamageModifierRow : PartRow<DamageModifier>
{
    public DamageModifierRow(DamageModifier loaded)
        : base(loaded)
    {
        DamageType = loaded.DamageType;
        ModifierType = loaded.ModifierType;
        DiceCount = loaded.DiceCount;
        DiceSize = loaded.DiceSize;
    }

    /// <summary>Fire, Poison...: free text, <see cref="DamageTypes.All"/> are suggested.</summary>
    [ObservableProperty]
    public partial string DamageType { get; set; }

    /// <summary>One of <see cref="DamageModifierTypes"/>.</summary>
    [ObservableProperty]
    public partial string ModifierType { get; set; }

    [ObservableProperty]
    public partial int DiceCount { get; set; }

    /// <summary>Faces of the dice (6 for d6).</summary>
    [ObservableProperty]
    public partial int DiceSize { get; set; }

    public static DamageModifierRow New() => new(new DamageModifier { ModifierType = DamageModifierTypes.Resistance });

    protected override void WriteTo(DamageModifier part)
    {
        part.DamageType = DamageType.Trim();
        part.ModifierType = ModifierType;
        part.DiceCount = DiceCount;
        part.DiceSize = DiceSize;
    }
}
