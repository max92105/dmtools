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
    /// <summary>Converts a 5e.tools spell (data/spells/spells-*.json) to a DM Tools <see cref="Spell"/>.</summary>
    public static class FiveEToolsSpellMapper
    {
        private static readonly Dictionary<string, string> Schools = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["A"] = "Abjuration", ["C"] = "Conjuration", ["D"] = "Divination", ["E"] = "Enchantment",
            ["V"] = "Evocation", ["I"] = "Illusion", ["N"] = "Necromancy", ["T"] = "Transmutation", ["P"] = "Psionic",
        };

        public static Spell Map(JObject sp)
        {
            var durations = ((sp["duration"] as JArray) ?? new JArray()).OfType<JObject>().ToList();

            var description = new List<string>();
            string text = T.Render(sp["entries"]);
            if (text.Length > 0) description.Add(text);
            string higher = T.Render(sp["entriesHigherLevel"]);
            if (higher.Length > 0) description.Add(higher);

            return new Spell
            {
                Id = Guid.NewGuid(),
                Name = (string)sp["name"],
                Source = (string)sp["source"],
                Level = (int?)sp["level"] ?? 0,
                School = Schools.TryGetValue((string)sp["school"] ?? "", out string school) ? school : (string)sp["school"],
                Ritual = (bool?)sp["meta"]?["ritual"] == true,
                Concentration = durations.Any(d => (bool?)d["concentration"] == true),
                CastingTime = MapTime(sp["time"] as JArray),
                Range = MapRange(sp["range"] as JObject),
                Components = MapComponents(sp["components"] as JObject),
                Duration = string.Join(" or ", durations.Select(MapDuration)),
                Classes = string.Join(", ", ((sp["classes"]?["fromClassList"] as JArray) ?? new JArray())
                    .Select(c => (string)c["name"]).Where(n => !string.IsNullOrEmpty(n)).Distinct().OrderBy(n => n)),
                Description = string.Join("\n", description),
            };
        }

        /// <summary>"1 action", "1 reaction, which you take when..."</summary>
        private static string MapTime(JArray times)
        {
            if (times == null) return "";
            return string.Join(" or ", times.OfType<JObject>().Select(t =>
            {
                int n = (int?)t["number"] ?? 1;
                string unit = (string)t["unit"] ?? "";
                if (unit == "bonus") unit = "bonus action";
                string s = n + " " + unit + (n > 1 ? "s" : "");
                if (t["condition"] != null) s += ", " + T.StripTags((string)t["condition"]);
                return s;
            }));
        }

        /// <summary>"150 feet", "Touch", "Self (15-foot cone)", "Sight"...</summary>
        private static string MapRange(JObject range)
        {
            if (range == null) return "";
            string type = (string)range["type"] ?? "";
            var distance = range["distance"] as JObject;
            string dType = (string)distance?["type"] ?? "";
            int? amount = (int?)distance?["amount"];

            if (type == "special") return "Special";
            if (type == "point")
            {
                switch (dType)
                {
                    case "self": return "Self";
                    case "touch": return "Touch";
                    case "sight": return "Sight";
                    case "unlimited": return "Unlimited";
                    default: return amount.HasValue ? Distance(amount.Value, dType) : T.TitleCase(dType);
                }
            }

            // Areas centered on the caster: radius, sphere, cone, line, cube, hemisphere
            string unit = dType == "miles" ? "mile" : "foot";
            return $"Self ({amount}-{unit} {type})";
        }

        private static string Distance(int amount, string unit)
        {
            if (unit == "feet") return amount + (amount == 1 ? " foot" : " feet");
            if (unit == "miles") return amount + (amount == 1 ? " mile" : " miles");
            return amount + " " + unit;
        }

        /// <summary>"V, S, M (a tiny ball of bat guano and sulfur)"</summary>
        private static string MapComponents(JObject c)
        {
            if (c == null) return "";
            var parts = new List<string>();
            if ((bool?)c["v"] == true) parts.Add("V");
            if ((bool?)c["s"] == true) parts.Add("S");
            if (c["m"] != null)
            {
                string material = c["m"].Type == JTokenType.Object ? (string)c["m"]["text"]
                    : c["m"].Type == JTokenType.String ? (string)c["m"] : null;
                parts.Add(string.IsNullOrEmpty(material) ? "M" : "M (" + T.StripTags(material) + ")");
            }
            if ((bool?)c["r"] == true) parts.Add("R");
            return string.Join(", ", parts);
        }

        /// <summary>"Instantaneous", "Concentration, up to 1 minute", "Until dispelled"...</summary>
        private static string MapDuration(JObject d)
        {
            switch ((string)d["type"])
            {
                case "instant": return "Instantaneous";
                case "special": return "Special";
                case "permanent":
                {
                    var ends = ((d["ends"] as JArray) ?? new JArray()).Select(e => (string)e).ToList();
                    if (ends.Count == 0) return "Permanent";
                    var words = ends.Select(e => e == "dispel" ? "dispelled" : e == "trigger" ? "triggered" : e == "discharge" ? "discharged" : e).ToList();
                    return "Until " + T.JoinConjunct(words, "or");
                }
                case "timed":
                {
                    var dur = d["duration"] as JObject;
                    int amount = (int?)dur?["amount"] ?? 1;
                    string unit = (string)dur?["type"] ?? "";
                    string text = amount + " " + unit + (amount > 1 ? "s" : "");
                    if ((bool?)dur?["upTo"] == true || (bool?)d["concentration"] == true) text = "up to " + text;
                    return (bool?)d["concentration"] == true ? "Concentration, " + text : T.CapitalizeFirst(text);
                }
                default: return T.TitleCase((string)d["type"] ?? "");
            }
        }
    }
}
