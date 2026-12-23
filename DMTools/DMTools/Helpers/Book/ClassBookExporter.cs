using Data.Objects;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace DMTools.Helpers.Book
{
    /// <summary>
    /// Exports a class and its subclasses as book pages, laid out like a class of the Player's Handbook:
    /// the class's lore (its opening under the drop cap, then its sections), the class table, "Class Features" (hit points,
    /// proficiencies, equipment, then every feature once, in level order), the optional class features, and the subclasses
    /// one after another under their title ("Primal Paths").
    /// </summary>
    public static class ClassBookExporter
    {
        /// <summary>A class table with more columns than this (besides Level, Proficiency Bonus and Features) spans both columns of the page.</summary>
        private const int MaxColumnsInAColumn = 3;

        private static readonly Regex ParenthesisRx = new Regex(@"\s*\([^)]*\)\s*$");
        private static readonly Regex OptionalRx = new Regex(@"^\*?\d+(st|nd|rd|th)-level\b[^\n]*\bfeature\b", RegexOptions.IgnoreCase);
        private static readonly Regex AsiStartRx = new Regex(@"^When you reach (\d+(?:st|nd|rd|th)) level,");

        public static void ExportPdf(CharacterClass cls, IEnumerable<Subclass> subclasses, string title, string footer, string intro, string pdfPath)
        {
            EdgePdfPrinter.Print(Build(cls, subclasses, title, footer, intro).ToHtml(), pdfPath);
        }

        public static BookDocument Build(CharacterClass cls, IEnumerable<Subclass> subclasses, string title, string footer, string intro)
        {
            var doc = new BookDocument { Title = title, Footer = footer };
            AddClass(doc, cls, subclasses, intro);
            return doc;
        }

        /// <summary>A class and the subclasses to print with it.</summary>
        public class Chapter
        {
            public CharacterClass Class { get; set; }
            public List<Subclass> Subclasses { get; set; } = new List<Subclass>();
        }

        /// <summary>Every class in one book, as the Player's Handbook's chapter: each starts a new page under its name.</summary>
        public static void ExportAllPdf(IEnumerable<Chapter> chapters, string title, string footer, string intro, string pdfPath)
        {
            EdgePdfPrinter.Print(BuildAll(chapters, title, footer, intro).ToHtml(), pdfPath, timeoutMs: 15 * 60 * 1000);
        }

        public static BookDocument BuildAll(IEnumerable<Chapter> chapters, string title, string footer, string intro)
        {
            var doc = new BookDocument { Title = title, Footer = footer };
            if (!string.IsNullOrWhiteSpace(intro)) doc.AddIntro(intro);
            foreach (var chapter in chapters)
            {
                doc.Add("<div class=\"page-break\"></div>");
                doc.Add("<h1 class=\"class-name keep-next\">" + BookText.Rich(chapter.Class.Name) + "</h1>");
                AddClass(doc, chapter.Class, chapter.Subclasses, null);
            }
            return doc;
        }

        private static void AddClass(BookDocument doc, CharacterClass cls, IEnumerable<Subclass> subclasses, string intro)
        {
            string lower = (cls.Name ?? "").ToLowerInvariant();

            // Lore: its opening paragraphs under the drop cap, then the class table, then the rest of the lore.
            var lore = BookText.Parse(cls.Description);
            int opening = lore.TakeWhile(b => b.Kind == BookBlockKind.Paragraph).Count();
            if (!string.IsNullOrWhiteSpace(intro)) doc.AddIntro(intro);
            else if (opening > 0)
            {
                doc.AddIntro(string.Join("\n", lore.Take(opening).Select(b => b.Text)));
                lore = lore.Skip(opening).ToList();
            }
            var features = CoreFeatures(cls.Features);
            doc.Add(ClassTable(cls));
            foreach (var block in lore) doc.Add(BookText.RenderAt(block, 3));

            // Class features.
            doc.Add("<h2 class=\"keep-next\">Class Features</h2>");
            doc.Add("<p>" + BookText.Encode($"As {Article(lower)} {lower}, you gain the following class features.") + "</p>");
            foreach (string block in Basics(cls)) doc.Add(block);
            foreach (var f in features) AddFeature(doc, f.Name, f.Description, 3, null);

            var optional = Collapse(cls.Features.Where(IsOptional).ToList());
            if (optional.Count > 0)
            {
                doc.Add("<h2 class=\"keep-next\">Optional Class Features</h2>");
                doc.Add("<p>" + BookText.Encode("These features are optional: you gain them only if your DM allows it. Each one says the level at which you gain it and the feature it enhances or replaces.") + "</p>");
                foreach (var f in optional)
                {
                    var lines = (f.Description ?? "").Replace("\r\n", "\n").Split('\n').ToList();
                    string subtitle = lines.Count > 0 && OptionalRx.IsMatch(lines[0].Trim()) ? lines[0].Trim().Trim('*') : null;
                    AddFeature(doc, f.Name, string.Join("\n", subtitle == null ? lines : lines.Skip(1)), 3, subtitle);
                }
            }

            // Subclasses, one after another.
            var subs = subclasses.ToList();
            if (subs.Count > 0)
            {
                doc.Add("<h2 class=\"keep-next\">" + BookText.Encode(Plural(string.IsNullOrWhiteSpace(cls.SubclassTitle) ? "Subclass" : cls.SubclassTitle)) + "</h2>");
                foreach (var s in subs) AddSubclass(doc, cls, s);
            }
        }

        // ── Features ─────────────────────────────────────────────────────────

        /// <summary>
        /// The features printed under "Class Features", as the book prints them: in level order, each one once (the first
        /// "Brutal Critical (1 die)" says what the later ones add, under the name "Brutal Critical"), without the reminders
        /// that the subclass grants a feature at a level ("Path feature") and without the optional features.
        /// </summary>
        public static List<ClassFeature> CoreFeatures(IEnumerable<ClassFeature> features)
        {
            var list = (features ?? Enumerable.Empty<ClassFeature>()).OrderBy(f => f.Level).ToList();
            var firstSubclassChoice = list.FirstOrDefault(f => f.GainsSubclassFeature);
            return Collapse(list.Where(f => !IsOptional(f) && (!f.GainsSubclassFeature || f == firstSubclassChoice)).ToList());
        }

        public static bool IsOptional(ClassFeature f)
            => OptionalRx.IsMatch(((f.Description ?? "").Replace("\r\n", "\n").Split('\n').FirstOrDefault() ?? "").Trim());

        /// <summary>One feature per name (without what is between parentheses at the end), the first one, in level order.</summary>
        private static List<ClassFeature> Collapse(List<ClassFeature> features)
        {
            var result = new List<ClassFeature>();
            foreach (var group in features.OrderBy(f => f.Level).GroupBy(f => BaseName(f.Name)))
            {
                var first = group.First();
                var levels = group.Select(f => f.Level).Distinct().OrderBy(l => l).ToList();
                string description = first.Description ?? "";
                // The book writes this one once, for all its levels.
                if (levels.Count > 1 && AsiStartRx.IsMatch(description))
                    description = AsiStartRx.Replace(description, "When you reach $1 level, and again at " + JoinAnd(levels.Skip(1).Select(Ordinal)) + " level,", 1);
                result.Add(new ClassFeature
                {
                    Level = first.Level,
                    Name = group.Count() > 1 ? group.Key : first.Name,
                    Description = description,
                    GainsSubclassFeature = first.GainsSubclassFeature,
                });
            }
            return result.OrderBy(f => f.Level).ToList();
        }

        private static string BaseName(string name) => ParenthesisRx.Replace((name ?? "").Trim(), "");

        /// <summary>The feature's heading (kept with what follows it), an optional italic line under it, then its text.</summary>
        private static void AddFeature(BookDocument doc, string name, string description, int headingTag, string subtitle)
        {
            doc.Add("<h" + headingTag + " class=\"keep-next\">" + BookText.Rich((name ?? "").Trim()) + "</h" + headingTag + ">");
            if (!string.IsNullOrEmpty(subtitle)) doc.Add("<p class=\"subtitle keep-next\">" + BookText.Rich(subtitle) + "</p>");
            foreach (var block in BookText.Parse(description)) doc.Add(BookText.RenderAt(block, headingTag + 1));
        }

        private static void AddSubclass(BookDocument doc, CharacterClass cls, Subclass s)
        {
            doc.Add("<h3 class=\"keep-next\">" + BookText.Rich((s.Name ?? "").Trim()) + "</h3>");
            foreach (var block in BookText.Parse(s.Description)) doc.Add(BookText.RenderAt(block, 4));
            if (s.Columns != null && s.Columns.Count > 0) doc.Add(SubclassTable(cls, s));
            foreach (var f in Collapse((s.Features ?? new List<ClassFeature>()).ToList()))
                AddFeature(doc, f.Name, f.Description, 4, null);
        }

        // ── Hit points, proficiencies, equipment ─────────────────────────────

        private static IEnumerable<string> Basics(CharacterClass c)
        {
            string lower = (c.Name ?? "").ToLowerInvariant();
            if (c.HitDie > 0)
            {
                yield return "<h4 class=\"keep-next\">Hit Points</h4>";
                yield return Field("Hit Dice", $"1d{c.HitDie} per {lower} level");
                yield return Field("Hit Points at 1st Level", $"{c.HitDie} + your Constitution modifier");
                yield return Field("Hit Points at Higher Levels", $"1d{c.HitDie} (or {c.HitDie / 2 + 1}) + your Constitution modifier per {lower} level after 1st");
            }

            if (new[] { c.ArmorProficiencies, c.WeaponProficiencies, c.ToolProficiencies, c.SavingThrows, c.Skills }.Any(v => !string.IsNullOrWhiteSpace(v)))
            {
                yield return "<h4 class=\"keep-next\">Proficiencies</h4>";
                yield return Field("Armor", Proficiencies(c.ArmorProficiencies));
                yield return Field("Weapons", Proficiencies(c.WeaponProficiencies));
                yield return Field("Tools", Proficiencies(c.ToolProficiencies));
                yield return Field("Saving Throws", string.IsNullOrWhiteSpace(c.SavingThrows) ? "None" : c.SavingThrows.Trim());
                yield return Field("Skills", Skills(c.Skills));
            }

            if (!string.IsNullOrWhiteSpace(c.StartingEquipment))
            {
                yield return "<h4 class=\"keep-next\">Equipment</h4>";
                // The book sets the choices' letters in italics: "(a) a greataxe or (b) any martial melee weapon".
                foreach (var block in BookText.Parse(c.StartingEquipment))
                    yield return Regex.Replace(BookText.RenderAt(block, 4), @"\(([a-c])\)", "(<em>$1</em>)");
            }

            string multiclassing = Multiclassing(c.Multiclassing);
            if (multiclassing != null) yield return multiclassing;
        }

        private static string Field(string label, string value)
            => "<p class=\"field\"><strong>" + BookText.Encode(label) + ":</strong> " + BookText.Rich(value) + "</p>";

        /// <summary>"light, medium, shields" → "Light armor, medium armor, shields"; "simple, martial" → "Simple weapons, martial weapons".</summary>
        public static string Proficiencies(string value)
        {
            var items = (value ?? "").Split(',').Select(i => i.Trim()).Where(i => i.Length > 0).ToList();
            if (items.Count == 0 || (items.Count == 1 && items[0].Equals("none", StringComparison.OrdinalIgnoreCase))) return "None";
            var lowerItems = items.Select(i => i.ToLowerInvariant()).ToList();
            if (lowerItems.Contains("light") && lowerItems.Contains("medium") && lowerItems.Contains("heavy"))
            {
                items = new[] { "all armor" }.Concat(items.Where(i => !new[] { "light", "medium", "heavy" }.Contains(i.ToLowerInvariant()))).ToList();
            }
            items = items.Select(i =>
            {
                switch (i.ToLowerInvariant())
                {
                    case "light": return "light armor";
                    case "medium": return "medium armor";
                    case "heavy": return "heavy armor";
                    case "simple": return "simple weapons";
                    case "martial": return "martial weapons";
                    default: return i;
                }
            }).ToList();
            return Capitalize(string.Join(", ", items));
        }

        private static readonly string[] Numbers = { "zero", "one", "two", "three", "four", "five", "six" };

        /// <summary>"Choose 2 from Arcana, Sleight Of Hand..." → "Choose two from Arcana, Sleight of Hand...".</summary>
        public static string Skills(string value)
        {
            if (string.IsNullOrWhiteSpace(value)) return "None";
            string s = Regex.Replace(value.Trim(), @"\b[Cc]hoose (\d)\b", m =>
            {
                int n = int.Parse(m.Groups[1].Value);
                return (m.Value[0] == 'C' ? "Choose " : "choose ") + (n < Numbers.Length ? Numbers[n] : m.Groups[1].Value);
            });
            return s.Replace("Sleight Of Hand", "Sleight of Hand");
        }

        /// <summary>The class's multiclassing rules ("Requirements: ...", "Proficiencies gained: armor: ...; weapons: ...") as a sidebar.</summary>
        private static string Multiclassing(string text)
        {
            var lines = (text ?? "").Replace("\r\n", "\n").Split('\n').Select(l => l.Trim()).Where(l => l.Length > 0).ToList();
            if (lines.Count == 0) return null;
            var sb = new StringBuilder("<div class=\"note\"><span class=\"bar top\"></span><h5>Multiclassing</h5>");
            foreach (string line in lines)
            {
                int colon = line.IndexOf(':');
                if (colon <= 0) { sb.Append("<p class=\"line\">").Append(BookText.Rich(line)).Append("</p>"); continue; }
                string label = line.Substring(0, colon).Trim(), rest = line.Substring(colon + 1).Trim();
                if (label.Equals("Proficiencies gained", StringComparison.OrdinalIgnoreCase)) rest = GainedProficiencies(rest);
                sb.Append("<p class=\"line\"><span class=\"run-in\">").Append(BookText.Encode(Capitalize(label))).Append(":</span> ").Append(BookText.Rich(rest)).Append("</p>");
            }
            return sb.Append("<span class=\"bar bottom\"></span></div>").ToString();
        }

        /// <summary>"armor: shields; weapons: simple, martial" → "Shields, simple weapons, martial weapons".</summary>
        private static string GainedProficiencies(string text)
        {
            var parts = new List<string>();
            foreach (string part in text.Split(';').Select(p => p.Trim()).Where(p => p.Length > 0))
            {
                int colon = part.IndexOf(':');
                string kind = colon > 0 ? part.Substring(0, colon).Trim().ToLowerInvariant() : "";
                string value = colon > 0 ? part.Substring(colon + 1).Trim() : part;
                if (kind == "armor" || kind == "weapons") value = Proficiencies(value);
                else if (kind == "skills") value = Regex.IsMatch(value, @"^choose 1 from", RegexOptions.IgnoreCase) ? "one skill from the class's skill list" : Skills(value);
                parts.Add(value.Trim());
            }
            return Capitalize(string.Join(", ", parts.Select((p, i) => i == 0 ? p : Uncapitalize(p))));
        }

        // ── Tables ───────────────────────────────────────────────────────────

        /// <summary>The class table, "The Barbarian": Level, Proficiency Bonus, Features, then the class's own columns.</summary>
        public static string ClassTable(CharacterClass cls)
        {
            var columns = cls.Columns ?? new List<ClassTableColumn>();
            var byLevel = (cls.Features ?? new List<ClassFeature>()).Where(f => !IsOptional(f))
                .GroupBy(f => f.Level).ToDictionary(g => g.Key, g => g.Select(f => f.Name).ToList());
            bool wide = columns.Count > MaxColumnsInAColumn;

            var rows = new List<List<string>>();
            for (int level = 1; level <= ClassTableColumn.Levels; level++)
            {
                var row = new List<string> { Ordinal(level), "+" + ClassTableHelper.ProficiencyBonus(level),
                    byLevel.TryGetValue(level, out var names) ? string.Join(", ", names) : "—" };
                row.AddRange(columns.Select(c => Value(c, level)));
                rows.Add(row);
            }
            var heads = new List<string> { "Level", "Proficiency Bonus", "Features" };
            return Table("The " + cls.Name, heads, columns, rows, "class-table " + (wide ? "wide" : "float"));
        }

        /// <summary>A subclass's own table (e.g. the Eldritch Knight's spellcasting), for the levels where it has a value.</summary>
        private static string SubclassTable(CharacterClass cls, Subclass s)
        {
            var columns = s.Columns;
            var rows = new List<List<string>>();
            for (int level = 1; level <= ClassTableColumn.Levels; level++)
            {
                var values = columns.Select(c => Value(c, level)).ToList();
                if (values.All(v => v == "—" || v == "0")) continue;
                rows.Add(new List<string> { Ordinal(level) }.Concat(values).ToList());
            }
            if (rows.Count == 0) return "";
            bool spells = columns.Any(c => (c.Group ?? "").IndexOf("spell", StringComparison.OrdinalIgnoreCase) >= 0 || (c.Name ?? "").IndexOf("Spell", StringComparison.OrdinalIgnoreCase) >= 0);
            string title = (string.IsNullOrWhiteSpace(s.ShortName) ? s.Name : s.ShortName) + (spells ? " Spellcasting" : "");
            return Table(title, new List<string> { cls.Name + " Level" }, columns, rows, "class-table sub-table " + (columns.Count > 7 ? "wide" : "float"));
        }

        /// <summary>
        /// A table whose first header cells are <paramref name="heads"/>, then one per column; columns of a group ("Spell Slots
        /// per Spell Level") get the group's name above them, over the first header row.
        /// </summary>
        private static string Table(string title, List<string> heads, List<ClassTableColumn> columns, List<List<string>> rows, string cssClass)
        {
            var sb = new StringBuilder("<div class=\"table-block " + cssClass + "\"><h5>" + BookText.Encode(title) + "</h5><table><thead>");
            bool grouped = columns.Any(c => !string.IsNullOrWhiteSpace(c.Group));
            if (grouped)
            {
                sb.Append("<tr class=\"group\">");
                foreach (string h in heads) sb.Append("<th rowspan=\"2\">").Append(BookText.Encode(h)).Append("</th>");
                for (int i = 0; i < columns.Count;)
                {
                    string group = (columns[i].Group ?? "").Trim();
                    int span = 1;
                    while (i + span < columns.Count && (columns[i + span].Group ?? "").Trim() == group && group.Length > 0) span++;
                    if (group.Length == 0) sb.Append("<th rowspan=\"2\">").Append(BookText.Encode(columns[i].Name)).Append("</th>");
                    else sb.Append("<th colspan=\"").Append(span).Append("\" class=\"group-head\">—").Append(BookText.Encode(group)).Append("—</th>");
                    i += span;
                }
                sb.Append("</tr><tr>");
                foreach (var c in columns.Where(c => !string.IsNullOrWhiteSpace(c.Group))) sb.Append("<th>").Append(BookText.Encode(c.Name)).Append("</th>");
                sb.Append("</tr>");
            }
            else
            {
                sb.Append("<tr>");
                foreach (string h in heads.Concat(columns.Select(c => c.Name))) sb.Append("<th>").Append(BookText.Encode(h)).Append("</th>");
                sb.Append("</tr>");
            }
            sb.Append("</thead><tbody>");
            foreach (var row in rows)
            {
                sb.Append("<tr>");
                foreach (string cell in row) sb.Append("<td>").Append(BookText.Rich(cell)).Append("</td>");
                sb.Append("</tr>");
            }
            return sb.Append("</tbody></table></div>").ToString();
        }

        private static string Value(ClassTableColumn c, int level)
        {
            string v = c.Values != null && level - 1 < c.Values.Count ? (c.Values[level - 1] ?? "").Trim() : "";
            return v.Length == 0 || v == "-" ? "—" : v;
        }

        // ── Words ────────────────────────────────────────────────────────────

        public static string Ordinal(int n)
        {
            int last2 = n % 100;
            string suffix = last2 >= 11 && last2 <= 13 ? "th" : (n % 10 == 1 ? "st" : n % 10 == 2 ? "nd" : n % 10 == 3 ? "rd" : "th");
            return n + suffix;
        }

        /// <summary>"8th" / "8th and 12th" / "8th, 12th, and 16th".</summary>
        private static string JoinAnd(IEnumerable<string> items)
        {
            var list = items.ToList();
            if (list.Count <= 1) return string.Join("", list);
            if (list.Count == 2) return list[0] + " and " + list[1];
            return string.Join(", ", list.Take(list.Count - 1)) + ", and " + list[list.Count - 1];
        }

        /// <summary>"Primal Path" → "Primal Paths", "Artificer Specialist" → "Artificer Specialists".</summary>
        public static string Plural(string title)
        {
            title = (title ?? "").Trim();
            if (title.Length == 0) return title;
            if (title.EndsWith("s", StringComparison.OrdinalIgnoreCase)) return title;
            if (title.EndsWith("y", StringComparison.OrdinalIgnoreCase) && title.Length > 1 && "aeiou".IndexOf(char.ToLowerInvariant(title[title.Length - 2])) < 0)
                return title.Substring(0, title.Length - 1) + "ies";
            return title + "s";
        }

        private static string Article(string word) => word.Length > 0 && "aeiou".IndexOf(word[0]) >= 0 ? "an" : "a";

        private static string Capitalize(string s) => string.IsNullOrEmpty(s) ? s : char.ToUpperInvariant(s[0]) + s.Substring(1);

        private static string Uncapitalize(string s)
            => string.IsNullOrEmpty(s) || (s.Length > 1 && char.IsUpper(s[1])) ? s : char.ToLowerInvariant(s[0]) + s.Substring(1);
    }
}
