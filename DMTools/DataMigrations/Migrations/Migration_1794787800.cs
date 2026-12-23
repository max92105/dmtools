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
    /// Brings the homebrew feats added by migration 1794787700 up to date with Homebrew/feats.json: corrected
    /// wording and grammar, one benefit per line (printed as a bulleted list by the PDF export), and two renamed
    /// feats. A feat is updated only while it is still exactly as 1794787700 added it
    /// (Homebrew/Previous/feats-1794787700.json): a feat edited in DM Tools since then is left as is.
    /// </summary>
    public class Migration_1794787800 : LiteDbMigration
    {
        public override long Version => 1794787800;
        public override string Description => "Homebrew feats: corrected wording and formatting";

        private const string Homebrew = "Homebrew";

        /// <summary>Old name → new name.</summary>
        private static readonly Dictionary<string, string> Renamed = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["Improve Synthesis"] = "Improved Synthesis",
            ["Advanced Characteristics: Saints"] = "Advanced Characteristics: Saint",
        };

        public override void Up(LiteDatabase db)
        {
            var col = db.GetCollection<Feat>("feats");
            var current = Read("feats.json").ToDictionary(f => (string)f["Name"], StringComparer.OrdinalIgnoreCase);
            var homebrew = col.Find(f => f.Source == Homebrew).ToList();

            int updated = 0, unchanged = 0;
            var kept = new List<string>();
            foreach (var old in Read("Previous.feats-1794787700.json"))
            {
                string oldName = (string)old["Name"];
                string newName = Renamed.TryGetValue(oldName, out var renamed) ? renamed : oldName;
                if (!current.TryGetValue(newName, out var corrected)) continue;

                var feat = homebrew.FirstOrDefault(f => string.Equals(f.Name, oldName, StringComparison.OrdinalIgnoreCase));
                if (feat == null) continue; // deleted, or already renamed

                if (Same(feat, corrected)) { unchanged++; continue; }
                if (!Same(feat, old)) { kept.Add(feat.Name); continue; }

                feat.Name = newName;
                feat.Prerequisite = (string)corrected["Prerequisite"];
                feat.AbilityIncrease = (string)corrected["AbilityIncrease"];
                feat.Description = (string)corrected["Description"];
                col.Update(feat);
                updated++;
            }

            Console.WriteLine($"  Homebrew feats: {updated} corrected, {unchanged} already up to date, {kept.Count} edited in DM Tools and left as is.");
            foreach (string name in kept) Console.WriteLine("    kept: " + name);
        }

        /// <summary>The old wording is not restored: the corrections are the players' ruleset too.</summary>
        public override void Down(LiteDatabase db)
        {
        }

        private static bool Same(Feat feat, JObject json)
            => string.Equals(feat.Name, (string)json["Name"], StringComparison.OrdinalIgnoreCase)
               && (feat.Prerequisite ?? "") == ((string)json["Prerequisite"] ?? "")
               && (feat.AbilityIncrease ?? "") == ((string)json["AbilityIncrease"] ?? "")
               && Normalize(feat.Description) == Normalize((string)json["Description"]);

        private static string Normalize(string text) => (text ?? "").Replace("\r\n", "\n").Trim();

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
