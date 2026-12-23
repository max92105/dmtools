using Data.Objects;
using LiteDB;
using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;

namespace DatabaseCreationTool.Migrations
{
    /// <summary>
    /// Brings the Race Points traits added by migration 1794787700 up to date with Homebrew/races.json: corrected
    /// wording and grammar, spell names in *italics*, and two renamed traits (Dwarf "Innate Language (Dwarvish)",
    /// Half-Orc "Bloodied Resilience"). The two files list the same traits in the same order. A trait is updated
    /// only while it is still exactly as 1794787700 added it (Homebrew/Previous/races-1794787700.json): a trait
    /// edited in DM Tools since then is left as is.
    /// </summary>
    public class Migration_1794787900 : LiteDbMigration
    {
        public override long Version => 1794787900;
        public override string Description => "Race Points traits: corrected wording and formatting";

        public override void Up(LiteDatabase db)
        {
            var races = db.GetCollection<Race>("races").FindAll().ToList();
            var col = db.GetCollection<RaceTrait>("raceTraits");
            var traits = col.FindAll().ToList();
            var previous = Read("Previous.races-1794787700.json");
            var current = Read("races.json");

            int updated = 0, unchanged = 0;
            var kept = new List<string>();
            var done = new HashSet<Guid>();
            for (int g = 0; g < Math.Min(previous.Count, current.Count); g++)
            {
                string raceName = (string)previous[g]["Name"];
                if (raceName != (string)current[g]["Name"]) continue;
                Guid raceId = raceName == null ? Guid.Empty : races.FirstOrDefault(r => string.Equals(r.Name, raceName, StringComparison.OrdinalIgnoreCase))?.Id ?? Guid.NewGuid();
                var ofRace = traits.Where(t => t.RaceId == raceId).ToList();

                var oldTraits = ((JArray)previous[g]["Traits"]).OfType<JObject>().ToList();
                var newTraits = ((JArray)current[g]["Traits"]).OfType<JObject>().ToList();
                for (int i = 0; i < Math.Min(oldTraits.Count, newTraits.Count); i++)
                {
                    JObject old = oldTraits[i], corrected = newTraits[i];
                    if (ofRace.Any(t => !done.Contains(t.Id) && Same(t, corrected) && !Same(t, old))) { unchanged++; continue; }

                    var trait = ofRace.FirstOrDefault(t => !done.Contains(t.Id) && Same(t, old));
                    if (trait == null)
                    {
                        if (ofRace.Any(t => t.Name == (string)old["Name"])) kept.Add((raceName ?? "Common") + ": " + (string)old["Name"]);
                        continue;
                    }

                    trait.Name = (string)corrected["Name"];
                    trait.Cost = (int)corrected["Cost"];
                    trait.Description = (string)corrected["Description"];
                    col.Update(trait);
                    done.Add(trait.Id);
                    updated++;
                }
            }

            Console.WriteLine($"  Race Points traits: {updated} corrected, {unchanged} already up to date, {kept.Count} edited in DM Tools and left as is.");
            foreach (string name in kept) Console.WriteLine("    kept: " + name);
        }

        /// <summary>The old wording is not restored: the corrections are the players' ruleset too.</summary>
        public override void Down(LiteDatabase db)
        {
        }

        private static bool Same(RaceTrait trait, JObject json)
            => trait.Name == (string)json["Name"] && trait.Cost == (int)json["Cost"]
               && (trait.Description ?? "").Replace("\r\n", "\n").Trim() == ((string)json["Description"] ?? "").Replace("\r\n", "\n").Trim();

        /// <summary>Reads Homebrew/&lt;file&gt; ("Previous.x.json" for Homebrew/Previous/x.json), embedded in this tool.</summary>
        private static List<JObject> Read(string file)
        {
            var assembly = Assembly.GetExecutingAssembly();
            string resource = assembly.GetManifestResourceNames().FirstOrDefault(n => n.EndsWith(".Homebrew." + file, StringComparison.OrdinalIgnoreCase))
                ?? throw new FileNotFoundException($"Embedded resource {file} not found in Homebrew.");
            using (var stream = assembly.GetManifestResourceStream(resource))
            using (var reader = new StreamReader(stream))
                return JArray.Parse(reader.ReadToEnd()).OfType<JObject>().ToList();
        }
    }
}
