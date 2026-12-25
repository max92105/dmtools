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
    /// Gives the text of the 5e.tools classes and subclasses (imported by 1794787500) the layout of the book, for the
    /// PDF export: "## " / "### " headings in the class lore, "Sidebar: " boxes, "&gt; " quotes and *spell names*
    /// (FiveEToolsText.RenderBook). The first import flattened all of these into plain lines.
    /// A text is replaced only while it is still exactly as 1794787500 imported it: text edited in DM Tools is kept.
    /// </summary>
    public class Migration_1794788000 : Migration
    {
        public override long Version => 1794788000;
        public override string Description => "Classes: keep the book layout of their text (headings, sidebars, quotes)";

        public override void Up(ILiteDatabase db, ILogger logger) => Convert(db, toBookText: true);


        private static void Convert(ILiteDatabase db, bool toBookText)
        {
            var classesCol = db.GetCollection<CharacterClass>("classes");
            var subclassesCol = db.GetCollection<Subclass>("subclasses");
            var classes = classesCol.FindAll().ToList();
            var subclasses = subclassesCol.FindAll().ToList();
            if (classes.Count(c => c.Source != "Homebrew") == 0)
            {
                Console.WriteLine("  No imported classes — nothing to do.");
                return;
            }

            string folder = FiveEToolsDataFolder.Find("5etools - Classes", "DMTOOLS_CLASSES_PATH");
            var counter = new Counter();

            foreach (string file in Directory.GetFiles(folder, "class-*.json").OrderBy(f => f))
            {
                var json = JObject.Parse(File.ReadAllText(file));
                foreach (var c in ((json["class"] as JArray) ?? new JArray()).OfType<JObject>())
                {
                    CharacterClass plain, book;
                    try { plain = FiveEToolsClassMapper.MapClass(c, bookText: false); book = FiveEToolsClassMapper.MapClass(c, bookText: true); }
                    catch (Exception ex) { Console.WriteLine($"  {c["name"]} ({c["source"]}) skipped: {ex.Message}"); continue; }
                    var from = toBookText ? plain : book;
                    var to = toBookText ? book : plain;

                    var stored = classes.FirstOrDefault(x => x.Name == plain.Name && x.Source == plain.Source);
                    if (stored == null) continue;

                    bool changed = Replace(stored.Description, from.Description, to.Description, v => stored.Description = v, counter);
                    changed |= ReplaceFeatures(stored.Features, from.Features, to.Features, counter, features => stored.Features = features);
                    if (changed) classesCol.Update(stored);

                    foreach (var s in ((c["subclasses"] as JArray) ?? new JArray()).OfType<JObject>())
                    {
                        Subclass plainSub, bookSub;
                        try { plainSub = FiveEToolsClassMapper.MapSubclass(s, plain, bookText: false); bookSub = FiveEToolsClassMapper.MapSubclass(s, plain, bookText: true); }
                        catch (Exception ex) { Console.WriteLine($"  {c["name"]}: {s["name"]} ({s["source"]}) skipped: {ex.Message}"); continue; }
                        var fromSub = toBookText ? plainSub : bookSub;
                        var toSub = toBookText ? bookSub : plainSub;

                        var storedSub = subclasses.FirstOrDefault(x => x.ClassId == stored.Id && x.Name == plainSub.Name && x.Source == plainSub.Source);
                        if (storedSub == null) continue;

                        bool subChanged = Replace(storedSub.Description, fromSub.Description, toSub.Description, v => storedSub.Description = v, counter);
                        subChanged |= ReplaceFeatures(storedSub.Features, fromSub.Features, toSub.Features, counter, features => storedSub.Features = features);
                        if (subChanged) subclassesCol.Update(storedSub);
                    }
                }
            }

            Console.WriteLine($"  {counter.Updated} texts updated, {counter.Same} already right, {counter.Kept} edited in DM Tools and kept as they are.");
        }

        /// <summary>The features are matched one by one, as the import added them (same level and name, in the same order).</summary>
        private static bool ReplaceFeatures(IReadOnlyList<ClassFeature> stored, IReadOnlyList<ClassFeature> from, IReadOnlyList<ClassFeature> to, Counter counter, Action<IReadOnlyList<ClassFeature>> set)
        {
            bool changed = false;
            var updated = stored.ToList();
            int n = Math.Min(stored.Count, Math.Min(from.Count, to.Count));
            for (int i = 0; i < n; i++)
            {
                var feature = stored[i];
                int index = i;
                if (feature.Level != from[i].Level || feature.Name != from[i].Name) { counter.Kept++; continue; }
                changed |= Replace(feature.Description, from[i].Description, to[i].Description, v => updated[index] = feature with { Description = v }, counter);
            }
            if (changed) set(updated);
            return changed;
        }

        private static bool Replace(string stored, string from, string to, Action<string> set, Counter counter)
        {
            string s = stored ?? "", f = from ?? "", t = to ?? "";
            if (s == t) { counter.Same++; return false; }
            if (s != f) { counter.Kept++; return false; }
            set(t);
            counter.Updated++;
            return true;
        }

        private class Counter { public int Updated, Same, Kept; }
    }
}
