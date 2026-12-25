// Not yet brought to the standards (phase 7, file by file): this line goes when it is.
#nullable disable
#pragma warning disable

using DMTools.Migrations.FiveETools.Mapping;
using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;

namespace DMTools.Migrations.FiveETools
{
    /// <summary>
    /// Builds the complete 5e.tools item list, the way the site's Items page does (Renderer.item in render.js):
    /// every item and item group (items.json), the mundane base items (items-base.json), the generic magic
    /// variants ("Antimagic Armor", "+1 Weapon"... magicvariants.json) and the specific variants the site
    /// generates by applying each generic variant to its matching base items ("Antimagic Plate Armor"...).
    /// "_copy" entries and "{#itemEntry ...}" references are resolved.
    /// </summary>
    public static class FiveEToolsItemLoader
    {
        public const string DataFolderName = "5etools - Items";

        // Properties a specific variant never takes from its base item.
        private static readonly string[] NotInheritedFromBase =
        {
            "value", "srd", "srd52", "basicRules", "basicRules2024", "page", "reprintedAs", "referenceSources",
            "hasFluff", "hasFluffImages",
        };

        // "inherits" properties that are not copied as they are on the generic variant itself.
        private static readonly HashSet<string> GenericBlocklist = new HashSet<string>
        {
            "entries", "propertyAdd", "namePrefix", "nameSuffix", "propertyRemove",
        };

        private static readonly Dictionary<string, string> DamageTypes = new Dictionary<string, string>
        {
            ["A"] = "acid", ["B"] = "bludgeoning", ["C"] = "cold", ["F"] = "fire", ["O"] = "force", ["L"] = "lightning",
            ["N"] = "necrotic", ["P"] = "piercing", ["I"] = "poison", ["Y"] = "psychic", ["R"] = "radiant",
            ["S"] = "slashing", ["T"] = "thunder",
        };

        private static readonly string[] InjectedBonuses =
        {
            "bonusAc", "bonusWeapon", "bonusWeaponAttack", "bonusWeaponDamage", "bonusWeaponCritDamage",
            "bonusSpellAttack", "bonusSpellSaveDc", "bonusSavingThrow",
        };

        private static readonly Regex PropertyInjector = new Regex(@"\{=([^}/]+)(?:/([^}]*))?\}", RegexOptions.Compiled);
        private static readonly Regex TemplateInjector = new Regex(@"\{\{([^}]+)\}\}", RegexOptions.Compiled);
        private static readonly Regex ItemEntryRef = new Regex(@"^\{#itemEntry ([^}]+)\}$", RegexOptions.Compiled);
        private static readonly Regex ExpressionVariable = new Regex(@"\[\[([^\]]+)\]\]", RegexOptions.Compiled);

        /// <summary>
        /// Returns every item of the data folder, resolved and ready for <see cref="FiveEToolsItemMapper.Map"/>.
        /// Nothing is filtered out; problems are reported in <paramref name="warnings"/>.
        /// </summary>
        public static List<JObject> Load(string folder, List<string> warnings)
        {
            var itemsJson = JObject.Parse(File.ReadAllText(Path.Combine(folder, "items.json")));
            var baseJson = ReadOptional(folder, "items-base.json", warnings);
            var variantJson = ReadOptional(folder, "magicvariants.json", warnings);

            var items = Objects(itemsJson["item"]);
            var groups = Objects(itemsJson["itemGroup"]);
            var baseItems = Objects(baseJson["baseitem"]);
            var variants = Objects(variantJson["magicvariant"]);

            // ── "_copy" entries ──
            var resolver = new FiveEToolsCopyResolver(items.Concat(groups).Concat(baseItems), null);
            items = ResolveAll(items, resolver, warnings);
            groups = ResolveAll(groups, resolver, warnings);
            baseItems = ResolveAll(baseItems, resolver, warnings);
            foreach (var g in groups) g["_isItemGroup"] = true;

            // A generic variant is identified by the source its variants inherit.
            foreach (var v in variants)
                if (v["source"] == null && v["inherits"]?["source"] != null) v["source"] = v["inherits"]["source"].DeepClone();
            var variantResolver = new FiveEToolsCopyResolver(variants, null);
            variants = ResolveAll(variants, variantResolver, warnings);

            warnings.AddRange(resolver.Warnings);
            warnings.AddRange(variantResolver.Warnings);

            // ── Magic variants ──
            foreach (var v in variants) AddInheritedPropertiesToSelf(v, warnings);
            var specificVariants = CreateSpecificVariants(baseItems, variants, warnings);

            var all = new List<JObject>(items.Count + groups.Count + baseItems.Count + variants.Count + specificVariants.Count);
            all.AddRange(items);
            all.AddRange(groups);
            all.AddRange(baseItems);
            all.AddRange(variants);
            all.AddRange(specificVariants);

            // ── "{#itemEntry Name|Source}" references to shared descriptions ──
            var templates = new Dictionary<string, JArray>(StringComparer.OrdinalIgnoreCase);
            foreach (var t in Objects(baseJson["itemEntry"]))
                if (t["entriesTemplate"] is JArray template)
                    templates[FiveEToolsCopyResolver.Key((string)t["name"], (string)t["source"])] = template;

            foreach (var entry in all)
            {
                if ((bool?)entry["hasRefs"] != true || !(entry["entries"] is JArray entries)) continue;
                entry["entries"] = ExpandItemEntryRefs(entries, entry, templates, warnings);
            }

            return all;
        }

        /// <summary>DMTOOLS_ITEMS_PATH, else "5etools - Items" next to the tool or in a parent folder, else asked.</summary>
        public static string FindDataFolder() => FiveEToolsDataFolder.Find(DataFolderName, "DMTOOLS_ITEMS_PATH");

        // ── Loading ──────────────────────────────────────────────────────────

        private static JObject ReadOptional(string folder, string fileName, List<string> warnings)
        {
            string path = Path.Combine(folder, fileName);
            if (File.Exists(path)) return JObject.Parse(File.ReadAllText(path));
            warnings.Add($"{fileName} not found in \"{folder}\": the items it holds are NOT imported.");
            return new JObject();
        }

        private static List<JObject> Objects(JToken array) => ((array as JArray) ?? new JArray()).OfType<JObject>().ToList();

        /// <summary>Resolves "_copy"; an entry that cannot be resolved is kept as it is rather than dropped.</summary>
        private static List<JObject> ResolveAll(List<JObject> entries, FiveEToolsCopyResolver resolver, List<string> warnings)
        {
            var result = new List<JObject>(entries.Count);
            foreach (var entry in entries)
            {
                try { result.Add(resolver.Resolve(entry)); }
                catch (Exception ex)
                {
                    warnings.Add($"{entry["name"]} ({entry["source"]}): copy not resolved, imported incomplete — {ex.Message}");
                    result.Add(entry);
                }
            }
            return result;
        }

        // ── Generic variants ─────────────────────────────────────────────────

        /// <summary>Port of Renderer.item._genericVariants_addInheritedPropertiesToSelf.</summary>
        private static void AddInheritedPropertiesToSelf(JObject generic, List<string> warnings)
        {
            if (!(generic["inherits"] is JObject inherits)) return;

            foreach (var p in inherits.Properties())
            {
                if (GenericBlocklist.Contains(p.Name)) continue;

                if (p.Value.Type == JTokenType.Null) generic.Remove(p.Name);
                else if (generic[p.Name] is JArray own && p.Value is JArray inherited) generic[p.Name] = new JArray(own.Concat(inherited));
                else generic[p.Name] = p.Value.DeepClone();
            }

            if (generic["entries"] == null && inherits["entries"] != null)
            {
                var values = new Dictionary<string, string>();
                foreach (var p in inherits.Properties())
                    if (p.Value is JValue v && v.Type != JTokenType.Null) values[p.Name] = Convert.ToString(v.Value, CultureInfo.InvariantCulture);
                generic["entries"] = MapStrings(inherits["entries"], s => ApplyProperties(s, values, $"{generic["name"]} ({generic["source"]})", warnings));
            }

            if (inherits["propertyAdd"] is JArray added)
                generic["property"] = new JArray(((generic["property"] as JArray) ?? new JArray()).Concat(added));
        }

        // ── Specific variants ────────────────────────────────────────────────

        /// <summary>Port of Renderer.item._createSpecificVariants: every generic variant applied to its matching base items.</summary>
        private static List<JObject> CreateSpecificVariants(List<JObject> baseItems, List<JObject> generics, List<string> warnings)
        {
            var result = new List<JObject>();
            var categories = generics.ToDictionary(g => g, g => new HashSet<string>());
            var baseNames = generics.ToDictionary(g => g, g => new List<string>());

            foreach (var baseItem in baseItems)
            {
                if (baseItem["packContents"] != null) continue; // e.g. "Arrows (20)"

                foreach (var generic in generics)
                {
                    if (!(generic["inherits"] is JObject) || !(generic["requires"] is JArray requires)) continue;
                    if (!IsEditionMatch((string)baseItem["edition"], (string)generic["edition"])) continue;
                    if (!requires.OfType<JObject>().Any(r => IsRequiresExcludesMatch(baseItem, r, isEvery: true))) continue;
                    if (IsRequiresExcludesMatch(baseItem, generic["excludes"] as JObject, isEvery: false)) continue;

                    try
                    {
                        var specific = CreateSpecificVariant(baseItem, generic, warnings);
                        result.Add(specific);
                        categories[generic].Add(FiveEToolsItemMapper.CategoryOf(specific));
                        baseNames[generic].Add((string)baseItem["name"]);
                    }
                    catch (Exception ex)
                    {
                        warnings.Add($"{generic["name"]} applied to {baseItem["name"]} ({baseItem["source"]}) not created: {ex.Message}");
                    }
                }
            }

            // The generic variant is listed with the kind of item it applies to, and the base items it covers.
            foreach (var generic in generics)
            {
                if (categories[generic].Count == 1) generic["_category"] = categories[generic].First();
                var names = baseNames[generic].Distinct(StringComparer.OrdinalIgnoreCase).OrderBy(n => n, StringComparer.OrdinalIgnoreCase).ToList();
                if (names.Count > 0) generic["_baseItemNames"] = new JArray(names);
            }

            return result;
        }

        /// <summary>
        /// 2014 ("classic") base items only take 2014 variants and 2024 ("one") base items only take 2024 or
        /// edition-less variants, so that "+1 Longsword" is not listed four times.
        /// </summary>
        private static bool IsEditionMatch(string baseEdition, string genericEdition)
        {
            if (baseEdition == genericEdition) return true;
            if (baseEdition == "classic") return false;
            if (baseEdition == null) return true;
            return genericEdition != "classic";
        }

        private static bool IsRequiresExcludesMatch(JToken candidate, JObject requirements, bool isEvery)
        {
            if (!(candidate is JObject c) || requirements == null) return false;

            foreach (var requirement in requirements.Properties())
            {
                bool isMatch = IsMatching(c[requirement.Name], requirement.Value, isEvery);
                if (isEvery && !isMatch) return false;
                if (!isEvery && isMatch) return true;
            }
            return isEvery;
        }

        private static bool IsMatching(JToken candidate, JToken requirement, bool isEvery)
        {
            if (requirement is JArray anyOf)
                return candidate is JArray values ? values.Any(v => anyOf.Any(r => IsSameValue(r, v))) : anyOf.Any(r => IsSameValue(r, candidate));

            // e.g. "customProperties": { ... }
            if (requirement is JObject nested) return IsRequiresExcludesMatch(candidate, nested, isEvery);

            return candidate is JArray list ? list.Any(v => IsSameValue(requirement, v)) : IsSameValue(requirement, candidate);
        }

        private static bool IsSameValue(JToken a, JToken b)
        {
            if (a == null || b == null || a.Type == JTokenType.Null || b.Type == JTokenType.Null) return false;
            return JToken.DeepEquals(a, b);
        }

        /// <summary>Port of Renderer.item._createSpecificVariants_createSpecificVariant.</summary>
        private static JObject CreateSpecificVariant(JObject baseItem, JObject generic, List<string> warnings)
        {
            var inherits = (JObject)generic["inherits"];
            var specific = (JObject)baseItem.DeepClone();
            foreach (string prop in NotInheritedFromBase) specific.Remove(prop);
            string who = $"{generic["name"]} applied to {baseItem["name"]} ({baseItem["source"]})";

            // "Remove" properties first, so that {"nameRemove": "Reagent", "nameSuffix": "Poisonous Reagent"} works.
            foreach (var p in inherits.Properties().OrderBy(p => p.Name.Contains("Remove") ? 0 : 1).ToList())
            {
                switch (p.Name)
                {
                    case "namePrefix": specific["name"] = (string)p.Value + (string)specific["name"]; break;
                    case "nameSuffix": specific["name"] = (string)specific["name"] + (string)p.Value; break;
                    case "nameRemove": specific["name"] = ((string)specific["name"]).Replace((string)p.Value, ""); break;

                    case "entries":
                    {
                        // The variant's text comes first, followed by the base item's own text.
                        var values = InjectableProps(baseItem, inherits, (string)generic["edition"]);
                        var merged = new JArray();
                        foreach (var e in AsArray(MapStrings(p.Value, s => ApplyProperties(s, values, who, warnings)))) merged.Add(e);
                        foreach (var e in (specific["entries"] as JArray) ?? new JArray()) merged.Add(e);
                        specific["entries"] = merged;
                        break;
                    }

                    case "vulnerable":
                    case "resist":
                    case "immune":
                    case "conditionImmune":
                        specific[p.Name] = Union(specific[p.Name] as JArray, p.Value as JArray);
                        break;

                    case "weightExpression":
                    case "valueExpression":
                    {
                        decimal? value = EvaluateExpression((string)p.Value, baseItem, specific);
                        if (value != null) specific[p.Name == "weightExpression" ? "weight" : "value"] = value.Value;
                        break;
                    }

                    case "barding": specific["bardingType"] = baseItem["type"]?.DeepClone(); break;

                    case "propertyAdd":
                    {
                        var properties = (specific["property"] as JArray) ?? new JArray();
                        var existing = new HashSet<string>(properties.Select(PropertyUid));
                        foreach (var added in AsArray(p.Value))
                            if (existing.Add(PropertyUid(added))) properties.Add(added.DeepClone());
                        specific["property"] = properties;
                        break;
                    }

                    case "propertyRemove":
                    {
                        if (!(specific["property"] is JArray properties)) break;
                        var removed = new HashSet<string>(AsArray(p.Value).Select(PropertyUid));
                        var kept = new JArray(properties.Where(x => !removed.Contains(PropertyUid(x))));
                        if (kept.Count > 0) specific["property"] = kept; else specific.Remove("property");
                        break;
                    }

                    default:
                        if (p.Value.Type == JTokenType.Null) specific.Remove(p.Name);
                        else specific[p.Name] = p.Value.DeepClone();
                        break;
                }
            }

            specific["_genericVariantName"] = generic["name"];
            return specific;
        }

        private static Dictionary<string, string> InjectableProps(JObject baseItem, JObject inherits, string genericEdition)
        {
            var values = new Dictionary<string, string> { ["baseName"] = (string)baseItem["name"] };

            if (DamageTypes.TryGetValue((string)baseItem["dmgType"] ?? "", out string dmgType))
                values["dmgType"] = genericEdition == "classic" ? dmgType : FiveEToolsText.TitleCase(dmgType); // 2024 capitalises

            foreach (string bonus in InjectedBonuses)
                if (inherits[bonus] is JValue v && v.Type != JTokenType.Null) values[bonus] = Convert.ToString(v.Value, CultureInfo.InvariantCulture);

            return values;
        }

        /// <summary>"{=bonusWeapon}", "{=baseName/l}"... (Renderer.applyProperties).</summary>
        private static string ApplyProperties(string text, Dictionary<string, string> values, string who, List<string> warnings)
        {
            if (text.IndexOf("{=", StringComparison.Ordinal) < 0) return text;

            return PropertyInjector.Replace(text, m =>
            {
                if (!values.TryGetValue(m.Groups[1].Value, out string value))
                {
                    warnings.Add($"{who}: no value for \"{m.Value}\".");
                    return "";
                }

                foreach (char modifier in m.Groups[2].Value)
                {
                    switch (modifier)
                    {
                        case 'a': value = value.Length > 0 && "aeiou".IndexOf(char.ToLowerInvariant(value[0])) >= 0 ? "an" : "a"; break;
                        case 'l': value = value.ToLowerInvariant(); break;
                        case 't': value = FiveEToolsText.TitleCase(value); break;
                        case 'u': value = value.ToUpperInvariant(); break;
                        default: warnings.Add($"{who}: unsupported modifier \"{modifier}\" in \"{m.Value}\"."); break;
                    }
                }
                return value;
            });
        }

        /// <summary>"[[baseItem.value]] + 50000" → 51500. Null when a variable has no value.</summary>
        private static decimal? EvaluateExpression(string expression, JObject baseItem, JObject specific)
        {
            bool missing = false;
            string resolved = ExpressionVariable.Replace(expression ?? "", m =>
            {
                string[] path = m.Groups[1].Value.Split('.');
                JToken value = path[0] == "baseItem" ? GetPath(baseItem, path.Skip(1))
                    : path[0] == "item" ? GetPath(specific, path.Skip(1))
                    : GetPath(specific, path);
                if (!(value is JValue v) || v.Type == JTokenType.Null) { missing = true; return "0"; }
                return Convert.ToString(v.Value, CultureInfo.InvariantCulture);
            });
            if (missing || resolved.Trim().Length == 0) return null;

            try
            {
                using (var table = new DataTable { Locale = CultureInfo.InvariantCulture })
                    return Convert.ToDecimal(table.Compute(resolved, null), CultureInfo.InvariantCulture);
            }
            catch (Exception)
            {
                return null;
            }
        }

        // ── "{#itemEntry ...}" references ────────────────────────────────────

        /// <summary>Replaces each "{#itemEntry Name|Source}" line with the shared description it points to.</summary>
        private static JArray ExpandItemEntryRefs(JArray entries, JObject item, Dictionary<string, JArray> templates, List<string> warnings)
        {
            var result = new JArray();
            foreach (var entry in entries)
            {
                if (entry.Type == JTokenType.String)
                {
                    var m = ItemEntryRef.Match((string)entry);
                    if (m.Success)
                    {
                        string[] parts = m.Groups[1].Value.Split('|');
                        string key = FiveEToolsCopyResolver.Key(parts[0], parts.Length > 1 && parts[1].Trim().Length > 0 ? parts[1] : "DMG");
                        if (templates.TryGetValue(key, out JArray template))
                        {
                            foreach (var t in template) result.Add(MapStrings(t, s => ApplyTemplate(s, item)));
                            continue;
                        }
                        warnings.Add($"{item["name"]} ({item["source"]}): shared description \"{m.Groups[1].Value}\" not found.");
                    }
                    result.Add(entry.DeepClone());
                }
                else if (entry is JArray nested) result.Add(ExpandItemEntryRefs(nested, item, templates, warnings));
                else if (entry is JObject o)
                {
                    var copy = new JObject();
                    foreach (var p in o.Properties())
                        copy[p.Name] = p.Value is JArray a ? ExpandItemEntryRefs(a, item, templates, warnings) : p.Value.DeepClone();
                    result.Add(copy);
                }
                else result.Add(entry.DeepClone());
            }
            return result;
        }

        /// <summary>"{{item.detail1}}", "{{getFullImmRes item.resist}}" (Renderer.utils.applyTemplate).</summary>
        private static string ApplyTemplate(string text, JObject item)
        {
            if (text.IndexOf("{{", StringComparison.Ordinal) < 0) return text;

            return TemplateInjector.Replace(text, m =>
            {
                string[] args = m.Groups[1].Value.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
                string[] path = args[args.Length - 1].Split('.');
                if (path[0] != "item") return "";

                JToken value = GetPath(item, path.Skip(1));
                if (value is JArray list)
                    return FiveEToolsText.JoinConjunct(list.Select(x => x.Type == JTokenType.String ? (string)x : FiveEToolsText.RenderInline(x)).ToList());
                return value is JValue v && v.Type != JTokenType.Null ? Convert.ToString(v.Value, CultureInfo.InvariantCulture) : "";
            });
        }

        // ── Small helpers ────────────────────────────────────────────────────

        /// <summary>A property is either "V|XPHB" or {"uid": "2H|XPHB", "note": "unless mounted"}.</summary>
        public static string PropertyUid(JToken property)
            => property is JObject o ? (string)o["uid"] ?? "" : property?.Type == JTokenType.String ? (string)property : "";

        private static JToken GetPath(JToken root, IEnumerable<string> path)
        {
            foreach (string key in path)
            {
                if (!(root is JObject o)) return null;
                root = o[key];
            }
            return root;
        }

        private static JArray AsArray(JToken token) => token == null ? new JArray() : token as JArray ?? new JArray(token);

        private static JArray Union(JArray first, JArray second)
        {
            var result = new JArray();
            foreach (var value in (first ?? new JArray()).Concat(second ?? new JArray()))
                if (!result.Any(x => JToken.DeepEquals(x, value))) result.Add(value.DeepClone());
            return result;
        }

        /// <summary>Copy of the token with every string value transformed.</summary>
        private static JToken MapStrings(JToken token, Func<string, string> transform)
        {
            switch (token.Type)
            {
                case JTokenType.String:
                    return transform((string)token);
                case JTokenType.Array:
                    return new JArray(((JArray)token).Select(x => MapStrings(x, transform)));
                case JTokenType.Object:
                {
                    var copy = new JObject();
                    foreach (var p in ((JObject)token).Properties()) copy[p.Name] = MapStrings(p.Value, transform);
                    return copy;
                }
                default:
                    return token.DeepClone();
            }
        }
    }
}
