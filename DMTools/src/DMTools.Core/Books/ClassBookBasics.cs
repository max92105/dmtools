using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using DMTools.Domain.Classes;

namespace DMTools.Core.Books;

/// <summary>The first blocks under "Class Features": hit points, proficiencies, equipment and multiclassing.</summary>
internal static partial class ClassBookBasics
{
    private const string None = "None";
    private const int EquipmentHeadingTag = 4;

    private static readonly string[] NumberWords = ["zero", "one", "two", "three", "four", "five", "six"];
    private static readonly string[] ArmorWeights = ["light", "medium", "heavy"];

    public static IEnumerable<string> Blocks(CharacterClass characterClass) =>
        HitPoints(characterClass)
            .Concat(Proficiencies(characterClass))
            .Concat(Equipment(characterClass))
            .Concat(Multiclassing(characterClass.Multiclassing));

    /// <summary>"light, medium, shields" â†’ "Light armor, medium armor, shields"; "simple, martial" â†’ "Simple weapons, martial weapons".</summary>
    public static string ProficiencyList(string value)
    {
        List<string> items = [.. value.Split(',').Select(item => item.Trim()).Where(item => item.Length > 0)];
        if (items.Count == 0 || (items.Count == 1 && items[0].Equals("none", StringComparison.OrdinalIgnoreCase)))
        {
            return None;
        }

        if (ArmorWeights.All(weight => items.Contains(weight, StringComparer.OrdinalIgnoreCase)))
        {
            items = ["all armor", .. items.Where(item => !ArmorWeights.Contains(item, StringComparer.OrdinalIgnoreCase))];
        }

        return EnglishText.Capitalize(string.Join(", ", items.Select(ProficiencyName)));
    }

    /// <summary>"Choose 2 from Arcana, Sleight Of Hand..." â†’ "Choose two from Arcana, Sleight of Hand...".</summary>
    public static string SkillChoice(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return None;
        }

        string text = ChooseANumber().Replace(value.Trim(), match =>
        {
            int count = int.Parse(match.Groups[1].Value, CultureInfo.InvariantCulture);
            string choose = match.Value[0] == 'C' ? "Choose " : "choose ";
            return choose + (count < NumberWords.Length ? NumberWords[count] : match.Groups[1].Value);
        });
        return text.Replace("Sleight Of Hand", "Sleight of Hand", StringComparison.Ordinal);
    }

    private static IEnumerable<string> HitPoints(CharacterClass characterClass)
    {
        int die = characterClass.HitDie;
        if (die <= 0)
        {
            yield break;
        }

        string name = characterClass.Name.ToLowerInvariant();
        int average = (die / 2) + 1;
        yield return "<h4 class=\"keep-next\">Hit Points</h4>";
        yield return Field("Hit Dice", $"1d{die} per {name} level");
        yield return Field("Hit Points at 1st Level", $"{die} + your Constitution modifier");
        yield return Field("Hit Points at Higher Levels", $"1d{die} (or {average}) + your Constitution modifier per {name} level after 1st");
    }

    private static IEnumerable<string> Proficiencies(CharacterClass characterClass)
    {
        string[] all = [characterClass.ArmorProficiencies, characterClass.WeaponProficiencies, characterClass.ToolProficiencies,
            characterClass.SavingThrows, characterClass.Skills];
        if (all.All(string.IsNullOrWhiteSpace))
        {
            yield break;
        }

        yield return "<h4 class=\"keep-next\">Proficiencies</h4>";
        yield return Field("Armor", ProficiencyList(characterClass.ArmorProficiencies));
        yield return Field("Weapons", ProficiencyList(characterClass.WeaponProficiencies));
        yield return Field("Tools", ProficiencyList(characterClass.ToolProficiencies));
        yield return Field("Saving Throws", string.IsNullOrWhiteSpace(characterClass.SavingThrows) ? None : characterClass.SavingThrows.Trim());
        yield return Field("Skills", SkillChoice(characterClass.Skills));
    }

    private static IEnumerable<string> Equipment(CharacterClass characterClass)
    {
        if (string.IsNullOrWhiteSpace(characterClass.StartingEquipment))
        {
            yield break;
        }

        yield return "<h4 class=\"keep-next\">Equipment</h4>";
        foreach (BookBlock block in BookText.Parse(characterClass.StartingEquipment))
        {
            // The book sets the choices' letters in italics: "(a) a greataxe or (b) any martial melee weapon".
            yield return ChoiceLetter().Replace(BookHtml.Block(block, EquipmentHeadingTag), "(<em>$1</em>)");
        }
    }

    /// <summary>The class's multiclassing rules ("Requirements: ...", "Proficiencies gained: armor: ...; weapons: ...") as a sidebar.</summary>
    private static IEnumerable<string> Multiclassing(string text)
    {
        List<string> lines = [.. BookText.Lines(text).Where(line => line.Length > 0)];
        if (lines.Count == 0)
        {
            yield break;
        }

        var html = new StringBuilder("<div class=\"note\"><span class=\"bar top\"></span><h5>Multiclassing</h5>");
        foreach (string line in lines)
        {
            html.Append(MulticlassingLine(line));
        }

        yield return html.Append("<span class=\"bar bottom\"></span></div>").ToString();
    }

    private static string MulticlassingLine(string line)
    {
        int colon = line.IndexOf(':', StringComparison.Ordinal);
        if (colon <= 0)
        {
            return "<p class=\"line\">" + BookHtml.Rich(line) + "</p>";
        }

        string label = line[..colon].Trim();
        string rest = line[(colon + 1)..].Trim();
        if (label.Equals("Proficiencies gained", StringComparison.OrdinalIgnoreCase))
        {
            rest = GainedProficiencies(rest);
        }

        return "<p class=\"line\"><span class=\"run-in\">" + BookHtml.Encode(EnglishText.Capitalize(label)) + ":</span> " + BookHtml.Rich(rest) + "</p>";
    }

    /// <summary>"armor: shields; weapons: simple, martial" â†’ "Shields, simple weapons, martial weapons".</summary>
    private static string GainedProficiencies(string text)
    {
        List<string> parts = [.. text.Split(';').Select(part => part.Trim()).Where(part => part.Length > 0).Select(GainedProficiency)];
        return EnglishText.Capitalize(string.Join(", ", parts.Select((part, index) => index == 0 ? part : EnglishText.Uncapitalize(part))));
    }

    private static string GainedProficiency(string part)
    {
        int colon = part.IndexOf(':', StringComparison.Ordinal);
        string kind = colon > 0 ? part[..colon].Trim().ToLowerInvariant() : "";
        string value = colon > 0 ? part[(colon + 1)..].Trim() : part;
        string gained = kind switch
        {
            "armor" or "weapons" => ProficiencyList(value),
            "skills" => ChooseOne().IsMatch(value) ? "one skill from the class's skill list" : SkillChoice(value),
            _ => value,
        };
        return gained.Trim();
    }

    private static string ProficiencyName(string item) => item.ToLowerInvariant() switch
    {
        "light" => "light armor",
        "medium" => "medium armor",
        "heavy" => "heavy armor",
        "simple" => "simple weapons",
        "martial" => "martial weapons",
        _ => item,
    };

    private static string Field(string label, string value) =>
        "<p class=\"field\"><strong>" + BookHtml.Encode(label) + ":</strong> " + BookHtml.Rich(value) + "</p>";

    [GeneratedRegex(@"\b[Cc]hoose (\d)\b")]
    private static partial Regex ChooseANumber();

    [GeneratedRegex(@"^choose 1 from", RegexOptions.IgnoreCase)]
    private static partial Regex ChooseOne();

    [GeneratedRegex(@"\(([a-c])\)")]
    private static partial Regex ChoiceLetter();
}
