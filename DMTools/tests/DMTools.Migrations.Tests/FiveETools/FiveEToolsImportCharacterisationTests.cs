using DMTools.Migrations.FiveETools.Mapping;
using System.Text.RegularExpressions;
using DMTools.Migrations.FiveETools;
using DMTools.TestKit;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace DMTools.Migrations.Tests.FiveETools;

/// <summary>
/// What the 5e.tools import makes of a few real entries of the data folders (monsters with copies, legendary groups and
/// spellcasting, items with variants, spells, feats, a class and a subclass), approved from the importer before it was
/// brought to the standards (phase 7): a change to the importer that changes what it makes shows here. The ids it makes
/// are new each time: they read "(id)".
/// </summary>
public sealed partial class FiveEToolsImportCharacterisationTests
{
    [Theory]
    [InlineData("Goblin", "MM")]
    [InlineData("Adult Red Dragon", "MM")]
    [InlineData("Lich", "MM")]
    [InlineData("Strahd von Zarovich", "CoS")]
    public void A_monster_is_imported_as_approved(string name, string source)
    {
        string folder = FiveEToolsDataFolder.Find("5eTools - Bestiary", "DMTOOLS_BESTIARY_PATH");
        List<JObject> monsters = [.. Directory.GetFiles(folder, "bestiary-*.json").Order(StringComparer.Ordinal).SelectMany(file => Array(file, "monster"))];
        var resolver = new FiveEToolsCopyResolver(monsters, Array(Path.Combine(folder, "traits.json"), "trait"));
        var groups = new FiveEToolsCopyResolver(Array(Path.Combine(folder, "meta.json"), "legendaryGroup"), null);
        JObject monster = resolver.Resolve(Named(monsters, name, source));
        JObject? group = monster["legendaryGroup"] is JObject reference
            ? groups.Resolve(Named(Array(Path.Combine(folder, "meta.json"), "legendaryGroup"), (string)reference["name"]!, (string)reference["source"]!))
            : null;

        Verify(FiveEToolsMonsterMapper.Map(monster, group!), "fiveetools-monster-" + name);
    }

    [Theory]
    [InlineData("Longsword")]
    [InlineData("Bag of Holding")]
    [InlineData("Potion of Healing")]
    [InlineData("+1 Longsword")]
    public void An_item_is_imported_as_approved(string name)
    {
        var warnings = new List<string>();
        List<JObject> items = FiveEToolsItemLoader.Load(FiveEToolsItemLoader.FindDataFolder(), warnings);

        JObject item = items.First(found => (string?)found["name"] == name);

        Verify(FiveEToolsItemMapper.Map(item), "fiveetools-item-" + name);
    }

    [Theory]
    [InlineData("Fireball", "PHB")]
    [InlineData("Wish", "PHB")]
    public void A_spell_is_imported_as_approved(string name, string source)
    {
        string folder = FiveEToolsDataFolder.Find("5etools - Spells", "DMTOOLS_SPELLS_PATH");
        List<JObject> spells = [.. Directory.GetFiles(folder, "spells-*.json").Order(StringComparer.Ordinal).SelectMany(file => Array(file, "spell"))];

        Verify(FiveEToolsSpellMapper.Map(Named(spells, name, source)), "fiveetools-spell-" + name);
    }

    [Theory]
    [InlineData("Alert", "PHB")]
    [InlineData("Resilient", "PHB")]
    public void A_feat_is_imported_as_approved(string name, string source)
    {
        string folder = FiveEToolsDataFolder.Find("5etools - Feats", "DMTOOLS_FEATS_PATH");

        Verify(FiveEToolsFeatMapper.Map(Named(Array(Path.Combine(folder, "feats.json"), "feat"), name, source)), "fiveetools-feat-" + name);
    }

    [Fact]
    public void A_class_and_its_subclass_are_imported_as_approved()
    {
        string folder = FiveEToolsDataFolder.Find("5etools - Classes", "DMTOOLS_CLASSES_PATH");
        JObject wizard = Named(Array(Path.Combine(folder, "class-wizard.json"), "class"), "Wizard", "PHB");
        Domain.Classes.CharacterClass mapped = FiveEToolsClassMapper.MapClass(wizard);
        JObject evocation = ((JArray?)wizard["subclasses"] ?? []).OfType<JObject>().First(subclass => ((string?)subclass["name"] ?? "").Contains("Evocation", StringComparison.Ordinal));

        Verify(new { Class = mapped, Subclass = FiveEToolsClassMapper.MapSubclass(evocation, mapped) }, "fiveetools-class-wizard");
    }

    private static void Verify(object mapped, string name) =>
        ApprovedFile.Verify(
            Ids().Replace(JsonConvert.SerializeObject(mapped, Formatting.Indented), "(id)"),
            NotAName().Replace(name, "-").ToLowerInvariant().Trim('-'),
            "json");

    private static List<JObject> Array(string file, string property) =>
        [.. ((JArray?)JObject.Parse(File.ReadAllText(file))[property] ?? []).OfType<JObject>()];

    private static JObject Named(IEnumerable<JObject> entries, string name, string source) =>
        entries.First(entry => (string?)entry["name"] == name && string.Equals((string?)entry["source"], source, StringComparison.OrdinalIgnoreCase));

    [GeneratedRegex("[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}")]
    private static partial Regex Ids();

    [GeneratedRegex("[^A-Za-z0-9]+")]
    private static partial Regex NotAName();
}
