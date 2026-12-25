using DMTools.Core.Classes;
using DMTools.Domain.Classes;

namespace DMTools.Core.Tests.Classes;

public sealed class ClassTableRowsTests
{
    [Fact]
    public void Each_level_has_its_bonus_features_and_values_with_missing_ones_empty()
    {
        // LiteDB gives null for an empty item of a list, and an old document can have fewer than 20 values.
        ClassTableColumn rages = new() { Name = "Rages", Values = ["2", null!, "3"] };
        ClassFeature[] features =
        [
            new() { Level = 1, Name = "Rage" },
            new() { Level = 1, Name = "Unarmored Defense" },
            new() { Level = 5, Name = "Extra Attack" },
        ];

        IReadOnlyList<ClassTableRow> rows = ClassTableRows.Of([rages], features);

        Assert.Equal(20, rows.Count);
        Assert.Equal(("1st", "+2", "Rage, Unarmored Defense", "2"), (rows[0].Level, rows[0].ProficiencyBonus, rows[0].Features, rows[0].Values[0]));
        Assert.Equal(("", "—"), (rows[1].Values[0], rows[1].Features));
        Assert.Equal(("+3", "Extra Attack"), (rows[4].ProficiencyBonus, rows[4].Features));
        Assert.Equal("", rows[19].Values[0]);
    }
}
