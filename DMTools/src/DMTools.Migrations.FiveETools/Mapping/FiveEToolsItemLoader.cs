using Newtonsoft.Json.Linq;

namespace DMTools.Migrations.FiveETools.Mapping;

/// <summary>
/// Builds the complete 5e.tools item list, the way the site's Items page does (Renderer.item in render.js):
/// every item and item group (items.json), the mundane base items (items-base.json), the generic magic
/// variants ("Antimagic Armor", "+1 Weapon"... magicvariants.json) and the specific variants the site
/// generates by applying each generic variant to its matching base items ("Antimagic Plate Armor"...).
/// "_copy" entries and "{#itemEntry ...}" references are resolved.
/// </summary>
public static partial class FiveEToolsItemLoader
{
    public const string DataFolderName = "5etools - Items";

    /// <summary>
    /// Returns every item of the data folder, resolved and ready for <see cref="FiveEToolsItemMapper.Map"/>.
    /// Nothing is filtered out; problems are reported in <paramref name="warnings"/>.
    /// </summary>
    public static List<JObject> Load(string folder, List<string> warnings)
    {
        ArgumentNullException.ThrowIfNull(warnings);
        JObject itemsFile = JObject.Parse(File.ReadAllText(Path.Combine(folder, "items.json")));
        JObject baseFile = ReadOptional(folder, "items-base.json", warnings);
        JObject variantFile = ReadOptional(folder, "magicvariants.json", warnings);

        List<JObject> items = Objects(itemsFile["item"]);
        List<JObject> groups = Objects(itemsFile["itemGroup"]);
        List<JObject> baseItems = Objects(baseFile["baseitem"]);
        List<JObject> variants = Objects(variantFile["magicvariant"]);

        // "_copy" entries.
        var resolver = new FiveEToolsCopyResolver(items.Concat(groups).Concat(baseItems), null);
        items = ResolveAll(items, resolver, warnings);
        groups = ResolveAll(groups, resolver, warnings);
        baseItems = ResolveAll(baseItems, resolver, warnings);
        groups.ForEach(group => group["_isItemGroup"] = true);

        // A generic variant is identified by the source its variants inherit.
        foreach (JObject variant in variants.Where(variant => variant["source"] == null && variant["inherits"]?["source"] != null))
        {
            variant["source"] = variant["inherits"]!["source"]!.DeepClone();
        }

        var variantResolver = new FiveEToolsCopyResolver(variants, null);
        variants = ResolveAll(variants, variantResolver, warnings);
        warnings.AddRange(resolver.Warnings);
        warnings.AddRange(variantResolver.Warnings);

        // Magic variants.
        variants.ForEach(variant => AddInheritedPropertiesToSelf(variant, warnings));
        List<JObject> all = [.. items, .. groups, .. baseItems, .. variants, .. CreateSpecificVariants(baseItems, variants, warnings)];

        ExpandItemEntryRefs(all, SharedDescriptions(baseFile), warnings);
        return all;
    }

    /// <summary>DMTOOLS_ITEMS_PATH, else "5etools - Items" next to the tool or in a parent folder.</summary>
    public static string FindDataFolder() => FiveEToolsDataFolder.Find(DataFolderName, "DMTOOLS_ITEMS_PATH");

    /// <summary>A property is either "V|XPHB" or {"uid": "2H|XPHB", "note": "unless mounted"}.</summary>
    public static string PropertyUid(JToken? property) => property switch
    {
        JObject detailed => (string?)detailed["uid"] ?? "",
        { Type: JTokenType.String } => (string)property!,
        _ => "",
    };

    private static JObject ReadOptional(string folder, string fileName, List<string> warnings)
    {
        string path = Path.Combine(folder, fileName);
        if (File.Exists(path))
        {
            return JObject.Parse(File.ReadAllText(path));
        }

        warnings.Add($"{fileName} not found in \"{folder}\": the items it holds are NOT imported.");
        return [];
    }

    private static List<JObject> Objects(JToken? array) => [.. FiveEToolsText.ArrayOf(array).OfType<JObject>()];

    /// <summary>Resolves "_copy"; an entry that cannot be resolved is kept as it is rather than dropped.</summary>
    private static List<JObject> ResolveAll(List<JObject> entries, FiveEToolsCopyResolver resolver, List<string> warnings)
    {
        List<JObject> result = new(entries.Count);
        foreach (JObject entry in entries)
        {
            try
            {
                result.Add(resolver.Resolve(entry));
            }
            catch (Exception exception)
            {
                // The data has no schema the code can trust: whatever the resolver throws, the entry is kept and noted.
                warnings.Add($"{Label(entry)}: copy not resolved, imported incomplete — {exception.Message}");
                result.Add(entry);
            }
        }

        return result;
    }

    /// <summary>"Longsword (PHB)", for warnings.</summary>
    private static string Label(JObject entry) => $"{FiveEToolsText.ValueText(entry["name"])} ({FiveEToolsText.ValueText(entry["source"])})";
}
