using System.Globalization;
using System.Text;
using DMTools.Domain.Classes;
using DMTools.Domain.Rules;

namespace DMTools.Core.Books;

/// <summary>The class table ("The Barbarian") and a subclass's own table ("Eldritch Knight Spellcasting").</summary>
internal static class ClassBookTables
{
    /// <summary>A class table with more columns than this (besides Level, Proficiency Bonus and Features) spans both page columns.</summary>
    private const int MaxClassColumnsInAPageColumn = 3;

    /// <summary>A subclass table with more columns than this spans both page columns.</summary>
    private const int MaxSubclassColumnsInAPageColumn = 7;

    private const string NoValue = "—";

    /// <summary>Level, Proficiency Bonus, Features, then the class's own columns.</summary>
    public static string ClassTable(CharacterClass characterClass)
    {
        Dictionary<int, List<string>> featuresByLevel = characterClass.Features
            .Where(feature => !ClassBook.IsOptional(feature))
            .GroupBy(feature => feature.Level)
            .ToDictionary(level => level.Key, level => level.Select(feature => feature.Name).ToList());

        List<List<string>> rows = [];
        for (int level = 1; level <= ClassTableColumn.Levels; level++)
        {
            string features = featuresByLevel.TryGetValue(level, out List<string>? names) ? string.Join(", ", names) : NoValue;
            string proficiencyBonus = "+" + ProficiencyBonus.ForLevel(level).ToString(CultureInfo.InvariantCulture);
            rows.Add([Ordinal.Of(level), proficiencyBonus, features, .. characterClass.Columns.Select(column => ValueAt(column, level))]);
        }

        bool wide = characterClass.Columns.Count > MaxClassColumnsInAPageColumn;
        return Table("The " + characterClass.Name, ["Level", "Proficiency Bonus", "Features"], characterClass.Columns, rows,
            "class-table " + (wide ? "wide" : "float"));
    }

    /// <summary>The levels where the subclass's columns have a value; empty when they never have one.</summary>
    public static string SubclassTable(CharacterClass characterClass, Subclass subclass)
    {
        IReadOnlyList<ClassTableColumn> columns = subclass.Columns;
        List<List<string>> rows = [];
        for (int level = 1; level <= ClassTableColumn.Levels; level++)
        {
            List<string> values = [.. columns.Select(column => ValueAt(column, level))];
            if (values.Any(value => value is not NoValue and not "0"))
            {
                rows.Add([Ordinal.Of(level), .. values]);
            }
        }

        if (rows.Count == 0)
        {
            return "";
        }

        string title = (string.IsNullOrWhiteSpace(subclass.ShortName) ? subclass.Name : subclass.ShortName)
            + (HasSpellColumns(columns) ? " Spellcasting" : "");
        bool wide = columns.Count > MaxSubclassColumnsInAPageColumn;
        return Table(title, [characterClass.Name + " Level"], columns, rows, "class-table sub-table " + (wide ? "wide" : "float"));
    }

    private static bool HasSpellColumns(IEnumerable<ClassTableColumn> columns) =>
        columns.Any(column => column.Group.Contains("spell", StringComparison.OrdinalIgnoreCase)
            || column.Name.Contains("Spell", StringComparison.OrdinalIgnoreCase));

    /// <summary>
    /// A table whose first header cells are <paramref name="heads"/>, then one per column; columns of a group ("Spell
    /// Slots per Spell Level") get the group's name above them, over the first header row.
    /// </summary>
    private static string Table(string title, IReadOnlyList<string> heads, IReadOnlyList<ClassTableColumn> columns, List<List<string>> rows, string cssClass)
    {
        var html = new StringBuilder("<div class=\"table-block " + cssClass + "\"><h5>" + BookHtml.Encode(title) + "</h5><table><thead>");
        if (columns.Any(column => !string.IsNullOrWhiteSpace(column.Group)))
        {
            AppendGroupedHeader(html, heads, columns);
        }
        else
        {
            html.Append("<tr>");
            foreach (string head in heads.Concat(columns.Select(column => column.Name)))
            {
                html.Append("<th>").Append(BookHtml.Encode(head)).Append("</th>");
            }

            html.Append("</tr>");
        }

        html.Append("</thead><tbody>");
        foreach (List<string> row in rows)
        {
            html.Append("<tr>");
            foreach (string cell in row)
            {
                html.Append("<td>").Append(BookHtml.Rich(cell)).Append("</td>");
            }

            html.Append("</tr>");
        }

        return html.Append("</tbody></table></div>").ToString();
    }

    /// <summary>Two header rows: the groups ("—Spell Slots per Spell Level—") over their columns' names.</summary>
    private static void AppendGroupedHeader(StringBuilder html, IReadOnlyList<string> heads, IReadOnlyList<ClassTableColumn> columns)
    {
        html.Append("<tr class=\"group\">");
        foreach (string head in heads)
        {
            html.Append("<th rowspan=\"2\">").Append(BookHtml.Encode(head)).Append("</th>");
        }

        for (int index = 0; index < columns.Count;)
        {
            string group = columns[index].Group.Trim();
            int span = 1;
            while (group.Length > 0 && index + span < columns.Count && columns[index + span].Group.Trim() == group)
            {
                span++;
            }

            if (group.Length == 0)
            {
                html.Append("<th rowspan=\"2\">").Append(BookHtml.Encode(columns[index].Name)).Append("</th>");
            }
            else
            {
                html.Append("<th colspan=\"").Append(span.ToString(CultureInfo.InvariantCulture)).Append("\" class=\"group-head\">—")
                    .Append(BookHtml.Encode(group)).Append("—</th>");
            }

            index += span;
        }

        html.Append("</tr><tr>");
        foreach (ClassTableColumn column in columns.Where(column => !string.IsNullOrWhiteSpace(column.Group)))
        {
            html.Append("<th>").Append(BookHtml.Encode(column.Name)).Append("</th>");
        }

        html.Append("</tr>");
    }

    /// <summary>The column's value at a level, or "—" when it has none.</summary>
    private static string ValueAt(ClassTableColumn column, int level)
    {
        // An old document can hold a null value in the list.
        string value = level - 1 < column.Values.Count ? column.Values[level - 1]?.Trim() ?? "" : "";
        return value.Length == 0 || value == "-" ? NoValue : value;
    }
}
