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
using DMTools.Migrations.FiveETools;
using LiteDB;
using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace DMTools.Migrations.FiveETools.Migrations
{
    /// <summary>
    /// Imports the 5e.tools classes and subclasses ("5etools - Classes" folder): hit die, proficiencies,
    /// class table (with spell slots) and every class / subclass feature.
    /// </summary>
    public class Migration_1794787500 : Migration
    {
        public override long Version => 1794787500;
        public override string Description => "Import the 5e.tools classes and subclasses";

        public override void Up(ILiteDatabase db, ILogger logger)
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

    }
}
