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
    /// Adds the homebrew content of our 5.5 ruleset (Homebrew/*.json, embedded in this tool): homebrew feats,
    /// the healing potion formulas, the house rules (Characteristics, Conditions, Healing, Race) and the
    /// Race Points races and traits.
    /// Only what is missing is added, so a database that already has this content (or edits of it) is left as is.
    /// </summary>
    public class Migration_1794787600 : LiteDbMigration
    {
        public override long Version => 1794787600;
        public override string Description => "Add the homebrew ruleset: feats, healing potions, house rules, Race Points traits";

        private const string Homebrew = "Homebrew";

        public override void Up(LiteDatabase db)
        {
            AddFeats(db);
            UpdatePotions(db);
            AddHouseRules(db);
            AddRaces(db);
        }

        /// <summary>Homebrew content is the players' work: rolling back leaves it in place.</summary>
        public override void Down(LiteDatabase db)
        {
        }

        // ── Feats ────────────────────────────────────────────────────────────

        private static void AddFeats(LiteDatabase db)
        {
            var col = db.GetCollection<Feat>("feats");
            var existing = new HashSet<string>(col.Find(f => f.Source == Homebrew).Select(f => f.Name), StringComparer.OrdinalIgnoreCase);

            var feats = Read("feats.json")
                .Where(f => !existing.Contains((string)f["Name"]))
                .Select(f => new Feat
                {
                    Id = Guid.NewGuid(),
                    Name = (string)f["Name"],
                    Source = Homebrew,
                    Prerequisite = (string)f["Prerequisite"],
                    AbilityIncrease = (string)f["AbilityIncrease"],
                    Description = (string)f["Description"],
                }).ToList();

            col.InsertBulk(feats);
            Console.WriteLine($"  Homebrew feats: {feats.Count} added, {existing.Count} already present.");
        }

        // ── Healing potions ──────────────────────────────────────────────────

        /// <summary>Gives the healing potions the hit-dice formulas (once: a potion already changed is skipped).</summary>
        private static void UpdatePotions(LiteDatabase db)
        {
            var col = db.GetCollection<Item>("items");
            int updated = 0;
            foreach (var p in Read("potions.json"))
            {
                string name = (string)p["Name"];
                var items = col.Find(i => i.Name == name).ToList();
                if (items.Count == 0) Console.WriteLine($"  {name} not found — import the items first (migration 1794787300).");

                foreach (var item in items.Where(i => (i.Description ?? "").IndexOf("Class Hit Dice", StringComparison.OrdinalIgnoreCase) < 0))
                {
                    item.Description = (string)p["Description"];
                    item.Properties = (string)p["Properties"];
                    col.Update(item);
                    updated++;
                }
            }
            Console.WriteLine($"  Healing potions: {updated} updated.");
        }

        // ── House rules ──────────────────────────────────────────────────────

        private static void AddHouseRules(LiteDatabase db)
        {
            var col = db.GetCollection<HouseRule>("houseRules");
            var all = col.FindAll().ToList();
            var existing = new HashSet<string>(all.Select(r => r.Title), StringComparer.OrdinalIgnoreCase);
            int order = all.Count == 0 ? 0 : all.Max(r => r.SortOrder) + 1;

            var rules = Read("house-rules.json")
                .Where(r => !existing.Contains((string)r["Title"]))
                .Select(r => new HouseRule { Id = Guid.NewGuid(), Title = (string)r["Title"], Content = (string)r["Content"], SortOrder = order++ })
                .ToList();

            col.InsertBulk(rules);
            Console.WriteLine($"  House rules: {rules.Count} added, {existing.Count} already present.");
        }

        // ── Race Points ──────────────────────────────────────────────────────

        /// <summary>
        /// A race that already exists keeps its traits as they are (they may have been edited);
        /// the common traits are added only when there are none.
        /// </summary>
        private static void AddRaces(LiteDatabase db)
        {
            var racesCol = db.GetCollection<Race>("races");
            var traitsCol = db.GetCollection<RaceTrait>("raceTraits");
            var races = racesCol.FindAll().ToList();
            bool hasCommon = traitsCol.Exists(t => t.RaceId == Guid.Empty);
            int raceOrder = races.Count == 0 ? 0 : races.Max(r => r.SortOrder) + 1;

            int racesAdded = 0, traitsAdded = 0;
            foreach (var group in Read("races.json"))
            {
                string raceName = (string)group["Name"];
                Guid raceId;
                if (raceName == null)
                {
                    if (hasCommon) continue;
                    raceId = Guid.Empty;
                }
                else
                {
                    if (races.Any(r => string.Equals(r.Name, raceName, StringComparison.OrdinalIgnoreCase))) continue;
                    var race = new Race { Id = Guid.NewGuid(), Name = raceName, SortOrder = raceOrder++ };
                    racesCol.Insert(race);
                    raceId = race.Id;
                    racesAdded++;
                }

                int order = 0;
                var traits = ((group["Traits"] as JArray) ?? new JArray()).OfType<JObject>().Select(t => new RaceTrait
                {
                    Id = Guid.NewGuid(),
                    RaceId = raceId,
                    Name = (string)t["Name"],
                    Cost = (int?)t["Cost"] ?? 0,
                    Description = (string)t["Description"],
                    SortOrder = order++,
                }).ToList();
                traitsCol.InsertBulk(traits);
                traitsAdded += traits.Count;
            }
            Console.WriteLine($"  Race Points: {racesAdded} races and {traitsAdded} traits added.");
        }

        // ── Data ─────────────────────────────────────────────────────────────

        /// <summary>Reads Homebrew/&lt;file&gt;, embedded in this tool.</summary>
        private static List<JObject> Read(string file)
        {
            var assembly = Assembly.GetExecutingAssembly();
            string resource = assembly.GetManifestResourceNames().FirstOrDefault(n => n.EndsWith(".Homebrew." + file, StringComparison.OrdinalIgnoreCase))
                ?? throw new FileNotFoundException($"Embedded resource Homebrew/{file} not found.");
            using (var stream = assembly.GetManifestResourceStream(resource))
            using (var reader = new StreamReader(stream))
                return JArray.Parse(reader.ReadToEnd()).OfType<JObject>().ToList();
        }
    }
}
