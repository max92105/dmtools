using DMTools.Core.Books;
using DMTools.Core.Classes;
using DMTools.Domain.Classes;
using DMTools.Domain.Rules;

namespace DMTools.Presentation.Classes;

/// <summary>
/// What the Classes page shows of a class or a subclass, as DM Tools 1.x does: the rules first (hit points,
/// proficiencies, spellcasting, equipment), the table, then the features by level.
/// </summary>
public static class ClassDetails
{
    public const string NoFeatures = "No features yet.";
    private const string None = "None";

    /// <summary>"PHB · d12 hit die · 5 primal paths".</summary>
    public static string MetaOf(CharacterClass characterClass, int subclassCount)
    {
        ArgumentNullException.ThrowIfNull(characterClass);
        string kind = SubclassWord(characterClass);
        return JoinMeta(characterClass.Source, characterClass.HitDie > 0 ? $"d{characterClass.HitDie} hit die" : "",
            $"{subclassCount} {kind}{(subclassCount == 1 ? "" : "s")}");
    }

    /// <summary>"XGE · Barbarian primal path".</summary>
    public static string MetaOf(Subclass subclass, CharacterClass? characterClass)
    {
        ArgumentNullException.ThrowIfNull(subclass);
        return JoinMeta(subclass.Source, characterClass is null ? "" : characterClass.Name + " " + SubclassWord(characterClass));
    }

    public static IReadOnlyList<object> Of(CharacterClass characterClass)
    {
        ArgumentNullException.ThrowIfNull(characterClass);
        List<object> blocks = [];
        string name = characterClass.Name.ToLowerInvariant();
        int die = characterClass.HitDie;
        if (die > 0)
        {
            blocks.Add(new DetailHeading("Hit Points"));
            blocks.Add(new DetailField("Hit Dice", $"1d{die} per {name} level"));
            blocks.Add(new DetailField("Hit Points at 1st Level", $"{die} + your Constitution modifier"));
            blocks.Add(new DetailField("Hit Points at Higher Levels", $"1d{die} (or {(die / 2) + 1}) + your Constitution modifier per {name} level after 1st"));
        }

        blocks.Add(new DetailHeading("Proficiencies"));
        blocks.Add(new DetailField("Armor", OrNone(characterClass.ArmorProficiencies)));
        blocks.Add(new DetailField("Weapons", OrNone(characterClass.WeaponProficiencies)));
        blocks.Add(new DetailField("Tools", OrNone(characterClass.ToolProficiencies)));
        blocks.Add(new DetailField("Saving Throws", OrNone(characterClass.SavingThrows)));
        blocks.Add(new DetailField("Skills", OrNone(characterClass.Skills)));
        AddSpellcasting(blocks, characterClass.SpellcastingAbility, characterClass.CasterProgression);
        AddText(blocks, "Equipment", characterClass.StartingEquipment);
        AddText(blocks, "Multiclassing", characterClass.Multiclassing);
        blocks.Add(new DetailHeading("The " + characterClass.Name));
        blocks.Add(Table(characterClass.Columns, characterClass.Features));
        AddFeatures(blocks, "Class Features", characterClass.Features);
        AddText(blocks, "About the " + characterClass.Name, characterClass.Description, isAside: true);
        return blocks;
    }

    public static IReadOnlyList<object> Of(Subclass subclass)
    {
        ArgumentNullException.ThrowIfNull(subclass);
        List<object> blocks = [];
        AddText(blocks, "Description", subclass.Description);
        AddSpellcasting(blocks, subclass.SpellcastingAbility, subclass.CasterProgression);
        if (subclass.Columns.Count > 0)
        {
            blocks.Add(new DetailHeading("Table"));
            blocks.Add(Table(subclass.Columns, subclass.Features));
        }

        AddFeatures(blocks, "Subclass Features", subclass.Features);
        return blocks;
    }

    /// <summary>"primal path", or "subclass" when the class names none.</summary>
    public static string SubclassWord(CharacterClass characterClass)
    {
        ArgumentNullException.ThrowIfNull(characterClass);
        return string.IsNullOrWhiteSpace(characterClass.SubclassTitle) ? "subclass" : characterClass.SubclassTitle.Trim().ToLowerInvariant();
    }

    private static DetailTable Table(IReadOnlyList<ClassTableColumn> columns, IReadOnlyList<ClassFeature> features) =>
        new(["Level", "Proficiency Bonus", "Features", .. columns.Select(column => column.Name)],
            ["", "", "", .. columns.Select(column => column.Group)],
            ClassTableRows.Of(columns, features));

    private static void AddSpellcasting(List<object> blocks, string ability, string progression)
    {
        if (string.IsNullOrWhiteSpace(ability) && string.IsNullOrWhiteSpace(progression))
        {
            return;
        }

        blocks.Add(new DetailHeading("Spellcasting"));
        if (!string.IsNullOrWhiteSpace(ability))
        {
            blocks.Add(new DetailField("Spellcasting Ability", ability));
        }

        if (!string.IsNullOrWhiteSpace(progression))
        {
            blocks.Add(new DetailField("Caster Progression", progression));
        }
    }

    private static void AddText(List<object> blocks, string heading, string text, bool isAside = false)
    {
        if (!string.IsNullOrWhiteSpace(text))
        {
            blocks.Add(new DetailHeading(heading));
            blocks.Add(new DetailText(BookText.Parse(text), isAside));
        }
    }

    private static void AddFeatures(List<object> blocks, string heading, IReadOnlyList<ClassFeature> features)
    {
        blocks.Add(new DetailHeading(heading));
        if (features.Count == 0)
        {
            blocks.Add(new DetailText([BookBlock.Paragraph(NoFeatures)], IsAside: true));
            return;
        }

        blocks.AddRange(features.OrderBy(feature => feature.Level).Select(feature =>
            new DetailFeature(Ordinal.Of(feature.Level) + " level", feature.Name, feature.GainsSubclassFeature, BookText.Parse(feature.Description))));
    }

    private static string OrNone(string value) => string.IsNullOrWhiteSpace(value) ? None : value;

    private static string JoinMeta(params string[] parts) => string.Join(" · ", parts.Where(part => part.Length > 0));
}
