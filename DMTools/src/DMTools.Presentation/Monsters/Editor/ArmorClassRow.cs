using CommunityToolkit.Mvvm.ComponentModel;
using DMTools.Domain.Monsters;

namespace DMTools.Presentation.Monsters.Editor;

/// <summary>An armor class: "15", or "17 (natural armor)". The first one is the monster's armor class.</summary>
public sealed partial class ArmorClassRow : PartRow<ArmorClassEntry>
{
    public const int UsualValue = 10;

    public ArmorClassRow(ArmorClassEntry loaded)
        : base(loaded)
    {
        // The stored label of an armor class without one is "Default": the editor shows an empty box.
        Label = loaded.Label == ArmorClassEntry.DefaultLabel ? "" : loaded.Label;
        Value = loaded.Value;
    }

    /// <summary>"natural armor"; empty for none.</summary>
    [ObservableProperty]
    public partial string Label { get; set; }

    [ObservableProperty]
    public partial int Value { get; set; }

    public static ArmorClassRow New() => new(new ArmorClassEntry { Value = UsualValue });

    protected override void WriteTo(ArmorClassEntry part)
    {
        string label = Label.Trim();
        part.Label = label.Length == 0 ? ArmorClassEntry.DefaultLabel : label;
        part.Value = Value;
    }
}
