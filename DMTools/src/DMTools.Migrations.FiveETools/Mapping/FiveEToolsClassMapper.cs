// Not yet brought to the standards (phase 7, file by file): this line goes when it is.
#nullable disable
#pragma warning disable

using DMTools.Migrations.FiveETools.Mapping;
using DMTools.Domain;
using DMTools.Domain.Classes;
using DMTools.Domain.Feats;
using DMTools.Domain.HouseRules;
using DMTools.Domain.Loot;
using DMTools.Domain.Monsters;
using DMTools.Domain.Races;
using DMTools.Domain.Rules;
using DMTools.Domain.Spells;
using DMTools.Migrations;
using DMTools.Persistence.Documents;
using Microsoft.Extensions.Logging;
using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.Linq;
using T = DMTools.Migrations.FiveETools.Mapping.FiveEToolsText;

namespace DMTools.Migrations.FiveETools
{
    /// <summary>
    /// Converts a 5e.tools class (data/class/class-*.json) and its subclasses to DM Tools
    /// <see cref="CharacterClass"/> / <see cref="Subclass"/>.
    /// </summary>
    public static class FiveEToolsClassMapper
    {
        /// <param name="bookText">
        /// Keep the layout of the book in the text (headings, sidebars, quotes, *spell names*: see FiveEToolsText.RenderBook).
        /// False gives the plain text of the first import, which Migration_1794788000 compares against.
        /// </param>
        public static CharacterClass MapClass(JObject c, bool bookText = true)
        {
            Func<JToken, string> render = Renderer(bookText);
            var start = c["startingProficiencies"] as JObject ?? new JObject();
            var cls = new CharacterClass
            {
                Id = Guid.NewGuid(),
                Name = (string)c["name"],
                Source = (string)c["source"],
                HitDie = (int?)c["hd"]?["faces"] ?? 0,
                SubclassTitle = T.StripTags((string)c["subclassTitle"]),
                SavingThrows = string.Join(", ", ((c["proficiency"] as JArray) ?? new JArray()).Select(p => T.AbilityFull((string)p))),
                ArmorProficiencies = JoinStrings(start["armor"]),
                WeaponProficiencies = JoinStrings(start["weapons"]),
                ToolProficiencies = JoinStrings(start["tools"]),
                Skills = MapSkills(start["skills"] as JArray),
                StartingEquipment = MapEquipment(c["startingEquipment"] as JObject),
                Multiclassing = MapMulticlassing(c["multiclassing"] as JObject),
                SpellcastingAbility = c["spellcastingAbility"] != null ? T.AbilityFull((string)c["spellcastingAbility"]) : null,
                CasterProgression = MapProgression((string)c["casterProgression"]),
                Description = bookText ? T.RenderBook(c["fluff"], 2) : T.Render(c["fluff"]),
                Columns = MapColumns(c["classTableGroups"] as JArray),
            };

            var levels = (c["classFeatures"] as JArray) ?? new JArray();
            var classFeatures = new List<ClassFeature>();
            for (int i = 0; i < levels.Count; i++)
                foreach (var f in ((levels[i] as JArray) ?? new JArray()).OfType<JObject>())
                    classFeatures.Add(new ClassFeature
                    {
                        Level = i + 1,
                        Name = T.StripTags((string)f["name"]),
                        Description = render(f["entries"]),
                        GainsSubclassFeature = (bool?)f["gainSubclassFeature"] == true,
                    });
            cls.Features = classFeatures;
            return cls;
        }

        /// <summary>
        /// Subclass features come in groups: group N is gained at the class's Nth "gain subclass feature" level.
        /// The first group holds the subclass introduction and its first features.
        /// </summary>
        public static Subclass MapSubclass(JObject s, CharacterClass cls, bool bookText = true)
        {
            Func<JToken, string> render = Renderer(bookText);
            var sub = new Subclass
            {
                Id = Guid.NewGuid(),
                ClassId = cls.Id,
                Name = T.StripTags((string)s["name"]),
                ShortName = T.StripTags((string)s["shortName"]),
                Source = (string)s["source"],
                SpellcastingAbility = s["spellcastingAbility"] != null ? T.AbilityFull((string)s["spellcastingAbility"]) : null,
                CasterProgression = MapProgression((string)s["casterProgression"]),
                Columns = MapColumns(s["subclassTableGroups"] as JArray),
            };

            var gainLevels = cls.Features.Where(f => f.GainsSubclassFeature).Select(f => f.Level).Distinct().OrderBy(l => l).ToList();
            var description = new List<string>();
            var features = new List<ClassFeature>();
            var groups = (s["subclassFeatures"] as JArray) ?? new JArray();

            for (int g = 0; g < groups.Count; g++)
            {
                int level = gainLevels.Count == 0 ? 1 : gainLevels[Math.Min(g, gainLevels.Count - 1)];
                ClassFeature current = null;

                foreach (var o in ((groups[g] as JArray) ?? new JArray()).OfType<JObject>())
                {
                    // A named object after the first group is a feature in itself.
                    if (o["name"] != null && g > 0)
                    {
                        features.Add(current = new ClassFeature { Level = level, Name = T.StripTags((string)o["name"]), Description = render(o["entries"]) });
                        continue;
                    }

                    foreach (var child in ((o["entries"] as JArray) ?? new JArray()))
                    {
                        if (child is JObject co && co["name"] != null)
                        {
                            features.Add(current = new ClassFeature
                            {
                                Level = level,
                                Name = T.StripTags((string)co["name"]),
                                Description = render(co["entries"] ?? co["items"] ?? co["entry"]),
                            });
                            continue;
                        }

                        string text = render(child);
                        if (text.Length == 0) continue;
                        if (current != null) features[features.Count - 1] = current = current with { Description = Append(current.Description, text) };
                        else if (g == 0) description.Add(text);
                        else features.Add(current = new ClassFeature { Level = level, Name = sub.ShortName ?? sub.Name, Description = text });
                    }
                }
            }

            sub.Description = string.Join("\n", description);
            sub.Features = features;
            return sub;
        }

        private static Func<JToken, string> Renderer(bool bookText)
            => bookText ? (Func<JToken, string>)(t => T.RenderBook(t, 0)) : T.Render;

        private static string Append(string a, string b) => string.IsNullOrEmpty(a) ? b : a + "\n" + b;

        // ── Class table ──────────────────────────────────────────────────────

        private static List<ClassTableColumn> MapColumns(JArray groups)
        {
            var columns = new List<ClassTableColumn>();
            foreach (var g in (groups ?? new JArray()).OfType<JObject>())
            {
                string group = T.StripTags((string)g["title"]) ?? "";
                bool slots = group.IndexOf("spell slot", StringComparison.OrdinalIgnoreCase) >= 0;
                var labels = ((g["colLabels"] as JArray) ?? new JArray()).ToList();
                var rows = ((g["rows"] as JArray) ?? new JArray()).ToList();

                for (int i = 0; i < labels.Count; i++)
                {
                    var column = new ClassTableColumn
                    {
                        Name = T.StripTags((string)labels[i]),
                        Group = slots ? ClassTableColumn.SpellSlotsGroup : (group.Length > 0 ? group : null),
                    };
                    var values = new List<string>();
                    for (int level = 0; level < ClassTableColumn.Levels; level++)
                    {
                        var cell = level < rows.Count && rows[level] is JArray r && i < r.Count ? r[i] : null;
                        string text = CellText(cell);
                        if (slots && (text == "0" || text == "")) text = "—";
                        values.Add(text);
                    }
                    columns.Add(column with { Values = values });
                }
            }
            return columns;
        }

        /// <summary>"2", "+2" (bonus), "+10 ft." (speed), "1d6" (dice), "Unlimited"...</summary>
        private static string CellText(JToken cell)
        {
            if (cell == null || cell.Type == JTokenType.Null) return "";
            if (cell.Type == JTokenType.String) return T.StripTags((string)cell);
            if (!(cell is JObject o)) return cell.ToString();

            switch ((string)o["type"])
            {
                case "bonus": return "+" + o["value"];
                case "bonusSpeed": return (int?)o["value"] == 0 ? "—" : "+" + o["value"] + " ft.";
                case "dice":
                    return string.Join(" + ", ((o["toRoll"] as JArray) ?? new JArray())
                        .Select(d => $"{(int?)d["number"] ?? 1}d{(int?)d["faces"] ?? 6}"));
                default: return T.RenderInline(o);
            }
        }

        // ── Text fields ──────────────────────────────────────────────────────

        private static string JoinStrings(JToken list)
        {
            if (!(list is JArray a) || a.Count == 0) return null;
            return string.Join(", ", a.Select(x => x.Type == JTokenType.String ? T.StripTags((string)x) : T.RenderInline(x)));
        }

        private static string MapSkills(JArray skills)
        {
            if (skills == null || skills.Count == 0) return null;
            var parts = new List<string>();
            foreach (var s in skills)
            {
                if (s is JObject o && o["choose"] is JObject choose)
                {
                    var from = ((choose["from"] as JArray) ?? new JArray()).Select(x => T.TitleCase((string)x)).ToList();
                    parts.Add($"Choose {(int?)choose["count"] ?? 1} from {T.JoinConjunct(from, "and")}");
                }
                else if (s is JObject any && any["any"] != null) parts.Add($"Choose any {any["any"]}");
                else if (s.Type == JTokenType.String) parts.Add(T.TitleCase((string)s));
            }
            return string.Join("; ", parts);
        }

        private static string MapEquipment(JObject eq)
        {
            if (eq == null) return null;
            var lines = new List<string>();
            if ((bool?)eq["additionalFromBackground"] == true)
                lines.Add("You start with the following equipment, in addition to the equipment granted by your background:");
            foreach (var line in ((eq["default"] as JArray) ?? new JArray()))
                lines.Add("• " + T.StripTags((string)line));
            if (eq["goldAlternative"] != null)
                lines.Add("Alternatively, you may start with " + T.StripTags((string)eq["goldAlternative"]) + " gp to buy your own equipment.");
            return string.Join("\n", lines);
        }

        private static string MapMulticlassing(JObject mc)
        {
            if (mc == null || !mc.HasValues) return null;
            var lines = new List<string>();
            if (mc["requirements"] is JObject req)
            {
                if (req["or"] is JArray or)
                    lines.Add("Requirements: " + string.Join(" or ", or.OfType<JObject>().SelectMany(Scores)));
                else
                    lines.Add("Requirements: " + string.Join(", ", Scores(req)));
            }
            if (mc["proficienciesGained"] is JObject gained)
            {
                var parts = new List<string>();
                foreach (var kv in gained.Properties())
                {
                    string value = kv.Name == "skills" ? MapSkills(kv.Value as JArray) : JoinStrings(kv.Value);
                    if (!string.IsNullOrEmpty(value)) parts.Add($"{kv.Name}: {value}");
                }
                if (parts.Count > 0) lines.Add("Proficiencies gained: " + string.Join("; ", parts));
            }
            string text = T.Render(mc["entries"]);
            if (text.Length > 0) lines.Add(text);
            return string.Join("\n", lines);
        }

        private static IEnumerable<string> Scores(JObject o)
            => o.Properties().Where(p => p.Name != "or").Select(p => $"{T.AbilityFull(p.Name)} {p.Value}");

        private static string MapProgression(string p)
        {
            switch ((p ?? "").ToLowerInvariant())
            {
                case "": return null;
                case "full": return "Full";
                case "pact": return "Pact";
                default: return p;
            }
        }
    }
}
