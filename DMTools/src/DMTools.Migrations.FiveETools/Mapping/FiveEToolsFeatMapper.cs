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
    /// <summary>Converts a 5e.tools feat (data/feats.json) to a DM Tools <see cref="Feat"/>.</summary>
    public static class FiveEToolsFeatMapper
    {
        private static readonly string[] AllAbilities = { "str", "dex", "con", "int", "wis", "cha" };

        public static Feat Map(JObject f)
        {
            return new Feat
            {
                Id = Guid.NewGuid(),
                Name = (string)f["name"],
                Source = (string)f["source"],
                Prerequisite = MapPrerequisites(f["prerequisite"] as JArray),
                AbilityIncrease = MapAbility(f["ability"] as JArray),
                Description = T.Render(f["entries"]),
            };
        }

        /// <summary>Each object of the array is an alternative ("A or B"); the parts of one object all apply.</summary>
        private static string MapPrerequisites(JArray prerequisites)
        {
            if (prerequisites == null) return null;
            var alternatives = prerequisites.OfType<JObject>().Select(MapPrerequisite).Where(s => s.Length > 0).ToList();
            return alternatives.Count == 0 ? null : string.Join("; or ", alternatives);
        }

        private static string MapPrerequisite(JObject p)
        {
            var parts = new List<string>();

            if (p["race"] is JArray races)
            {
                var names = races.OfType<JObject>().Select(r =>
                {
                    string name = T.TitleCase((string)r["name"]);
                    return r["subrace"] != null ? $"{name} ({r["subrace"]})" : name;
                }).ToList();
                parts.Add(T.JoinConjunct(names, "or"));
            }

            if (p["ability"] is JArray abilities)
            {
                var scores = abilities.OfType<JObject>()
                    .SelectMany(a => a.Properties().Select(kv => $"{T.AbilityFull(kv.Name)} {kv.Value} or higher"))
                    .ToList();
                parts.Add(T.JoinConjunct(scores, "or"));
            }

            if (p["spellcasting"] != null && (bool?)p["spellcasting"] == true)
                parts.Add("The ability to cast at least one spell");

            if (p["proficiency"] is JArray proficiencies)
            {
                foreach (var prof in proficiencies.OfType<JObject>())
                    foreach (var kv in prof.Properties())
                        parts.Add($"Proficiency with {kv.Value} {kv.Name}");
            }

            if (p["level"] != null)
            {
                var level = p["level"];
                int lvl = level.Type == JTokenType.Object ? (int?)level["level"] ?? 1 : (int?)level ?? 1;
                string cls = level.Type == JTokenType.Object ? (string)level["class"]?["name"] : null;
                parts.Add($"{T.Ordinal(lvl)} level" + (cls != null ? " " + cls : ""));
            }

            if (p["other"] != null) parts.Add(T.StripTags((string)p["other"]));

            return string.Join(", ", parts.Where(s => !string.IsNullOrEmpty(s)));
        }

        /// <summary>"+1 Constitution", "+1 to Strength or Dexterity", "+1 to one ability score of your choice".</summary>
        private static string MapAbility(JArray ability)
        {
            if (ability == null) return null;
            var parts = new List<string>();
            foreach (var a in ability.OfType<JObject>())
            {
                if (a["choose"] is JObject choose)
                {
                    var from = ((choose["from"] as JArray) ?? new JArray()).Select(x => (string)x).ToList();
                    int amount = (int?)choose["amount"] ?? 1;
                    int count = (int?)choose["count"] ?? 1;
                    string which = AllAbilities.All(from.Contains)
                        ? (count > 1 ? $"{count} ability scores" : "one ability score") + " of your choice"
                        : T.JoinConjunct(from.Select(T.AbilityFull).ToList(), "or");
                    parts.Add($"+{amount} to {which}");
                }
                foreach (var kv in a.Properties().Where(kv => kv.Name != "choose"))
                    parts.Add($"+{kv.Value} {T.AbilityFull(kv.Name)}");
            }
            return parts.Count == 0 ? null : string.Join("; ", parts);
        }
    }
}
