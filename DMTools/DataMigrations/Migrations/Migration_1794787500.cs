using Data.Objects;
using DatabaseCreationTool.FiveETools;
using LiteDB;
using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace DatabaseCreationTool.Migrations
{
    /// <summary>
    /// Imports the 5e.tools classes and subclasses ("5etools - Classes" folder): hit die, proficiencies,
    /// class table (with spell slots) and every class / subclass feature.
    /// </summary>
    public class Migration_1794787500 : LiteDbMigration
    {
        public override long Version => 1794787500;
        public override string Description => "Import the 5e.tools classes and subclasses";

        // Reads source files on disk (5e.tools data): only the DatabaseCreationTool runs it.
        public override bool NeedsSourceFiles => true;

        public override void Up(LiteDatabase db)
        {
            var classesCol = db.GetCollection<CharacterClass>("classes");
            var subclassesCol = db.GetCollection<Subclass>("subclasses");
            if (classesCol.Count(c => c.Source != "Homebrew") > 0)
            {
                Console.WriteLine("  Classes already present — skipping.");
                return;
            }

            string folder = FiveEToolsDataFolder.Find("5etools - Classes", "DMTOOLS_CLASSES_PATH");
            Console.WriteLine("  Classes folder: " + folder);

            var classes = new List<CharacterClass>();
            var subclasses = new List<Subclass>();
            foreach (string file in Directory.GetFiles(folder, "class-*.json").OrderBy(f => f))
            {
                var json = JObject.Parse(File.ReadAllText(file));
                foreach (var c in ((json["class"] as JArray) ?? new JArray()).OfType<JObject>())
                {
                    CharacterClass cls;
                    try { cls = FiveEToolsClassMapper.MapClass(c); }
                    catch (Exception ex) { Console.WriteLine($"  {c["name"]} ({c["source"]}) not imported: {ex.Message}"); continue; }
                    classes.Add(cls);

                    foreach (var s in ((c["subclasses"] as JArray) ?? new JArray()).OfType<JObject>())
                    {
                        try { subclasses.Add(FiveEToolsClassMapper.MapSubclass(s, cls)); }
                        catch (Exception ex) { Console.WriteLine($"  {c["name"]}: {s["name"]} ({s["source"]}) not imported: {ex.Message}"); }
                    }
                }
            }

            classesCol.InsertBulk(classes);
            subclassesCol.InsertBulk(subclasses);
            classesCol.EnsureIndex(c => c.Name);
            subclassesCol.EnsureIndex(s => s.ClassId);
            Console.WriteLine($"  Imported {classes.Count} classes and {subclasses.Count} subclasses.");
        }

        public override void Down(LiteDatabase db)
        {
            db.DropCollection("classes");
            db.DropCollection("subclasses");
        }
    }
}
