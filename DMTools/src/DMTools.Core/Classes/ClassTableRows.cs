using System.Globalization;
using DMTools.Domain.Classes;
using DMTools.Domain.Rules;

namespace DMTools.Core.Classes;

/// <summary>A row of a class table as the Classes page shows it: one level.</summary>
/// <param name="Level">"1st".</param>
/// <param name="ProficiencyBonus">"+2".</param>
/// <param name="Features">The features gained at the level, "Rage, Unarmored Defense"; "—" for none.</param>
/// <param name="Values">The value of each column at the level ("2", "1d6"); empty where there is none.</param>
public sealed record ClassTableRow(string Level, string ProficiencyBonus, string Features, IReadOnlyList<string> Values);

/// <summary>The rows of a class table, levels 1 to 20.</summary>
public static class ClassTableRows
{
    private const string NoFeature = "—";

    /// <param name="columns">The table's columns (a value list may be short, or hold a null: LiteDB stores an empty item as null).</param>
    /// <param name="features">The features listed in the Features column.</param>
    public static IReadOnlyList<ClassTableRow> Of(IReadOnlyList<ClassTableColumn> columns, IEnumerable<ClassFeature> features)
    {
        ArgumentNullException.ThrowIfNull(columns);
        ILookup<int, string> byLevel = features.OrderBy(feature => feature.Level).ToLookup(feature => feature.Level, feature => feature.Name);
        return
        [
            .. Enumerable.Range(1, ClassTableColumn.Levels).Select(level => new ClassTableRow(
                Ordinal.Of(level),
                "+" + ProficiencyBonus.ForLevel(level).ToString(CultureInfo.InvariantCulture),
                byLevel[level].Any() ? string.Join(", ", byLevel[level]) : NoFeature,
                [.. columns.Select(column => ValueAt(column, level))])),
        ];
    }

    /// <summary>The column's value at a level; empty when it has none.</summary>
    public static string ValueAt(ClassTableColumn column, int level)
    {
        ArgumentNullException.ThrowIfNull(column);
        return level >= 1 && level <= column.Values.Count ? column.Values[level - 1] ?? "" : "";
    }
}
