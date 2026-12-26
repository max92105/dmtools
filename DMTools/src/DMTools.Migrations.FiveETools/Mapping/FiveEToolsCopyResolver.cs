using Newtonsoft.Json.Linq;

namespace DMTools.Migrations.FiveETools.Mapping;

/// <summary>
/// Resolves 5e.tools entities that are written as a copy of another one ("_copy" with "_mod" modifications),
/// including "_trait" / "_templates" templates from traits.json.
/// Port of DataUtil.generic.copyApplier from the 5e.tools source.
/// </summary>
public sealed partial class FiveEToolsCopyResolver
{
    /// <summary>Properties never inherited from the base unless "_preserve" asks for them.</summary>
    private static readonly HashSet<string> PreserveOnly = new(StringComparer.Ordinal)
    {
        "page", "otherSources", "referenceSources", "srd", "srd52", "basicRules", "basicRules2024",
        "reprintedAs", "hasFluff", "hasFluffImages", "hasToken", "tokenCredit",

        // monster specific
        "legendaryGroup", "environment", "soundClip", "altArt", "variant", "dragonCastingColor", "familiar",
    };

    /// <summary>Properties targeted by the "*" modification key.</summary>
    private static readonly string[] CopyEntryProps =
    [
        "action", "bonus", "reaction", "trait", "legendary", "mythic", "variant", "spellcasting",
        "actionHeader", "bonusHeader", "reactionHeader", "legendaryHeader", "mythicHeader",
    ];

    private readonly Dictionary<string, JObject> _byKey = new(StringComparer.OrdinalIgnoreCase);
    private readonly List<JObject> _templates;
    private readonly Dictionary<string, JObject> _resolved = new(StringComparer.Ordinal);
    private readonly HashSet<string> _inProgress = new(StringComparer.Ordinal);

    /// <param name="entities">Every entity a copy can name as its base.</param>
    /// <param name="templates">The templates of traits.json, or null.</param>
    public FiveEToolsCopyResolver(IEnumerable<JObject> entities, IEnumerable<JObject>? templates)
    {
        ArgumentNullException.ThrowIfNull(entities);
        foreach (JObject entity in entities)
        {
            _byKey[Key((string?)entity["name"], (string?)entity["source"])] = entity;
        }

        _templates = templates?.ToList() ?? [];
    }

    /// <summary>Problems met while resolving (unknown modes, missing items...). The monster is still imported.</summary>
    public List<string> Warnings { get; } = [];

    /// <summary>"Goblin|MM": how an entity is found by name and source.</summary>
    public static string Key(string? name, string? source) => (name ?? "").Trim() + "|" + (source ?? "").Trim();

    /// <summary>Returns the fully resolved entity (a new object when it is a copy, the same one each time).</summary>
    public JObject Resolve(JObject entity)
    {
        ArgumentNullException.ThrowIfNull(entity);
        if (entity["_copy"] == null)
        {
            return entity;
        }

        string key = Key((string?)entity["name"], (string?)entity["source"]);
        if (_resolved.TryGetValue(key, out JObject? done))
        {
            return done;
        }

        if (!_inProgress.Add(key))
        {
            throw new InvalidOperationException("Circular _copy on " + key);
        }

        try
        {
            var copyMeta = (JObject)entity["_copy"]!;
            string baseKey = Key((string?)copyMeta["name"], (string?)copyMeta["source"]);
            if (!_byKey.TryGetValue(baseKey, out JObject? baseEntity))
            {
                throw new InvalidOperationException("Base monster not found: " + baseKey);
            }

            var copyFrom = (JObject)Resolve(baseEntity).DeepClone();
            var copyTo = (JObject)entity.DeepClone();
            ApplyCopy(copyFrom, copyTo);
            _resolved[key] = copyTo;
            return copyTo;
        }
        finally
        {
            _inProgress.Remove(key);
        }
    }

    private void ApplyCopy(JObject copyFrom, JObject copyTo)
    {
        string who = $"{FiveEToolsText.ValueText(copyTo["name"])} ({FiveEToolsText.ValueText(copyTo["source"])})";
        var copyMeta = (JObject)copyTo["_copy"]!;
        List<JObject> templates = FindTemplates(copyMeta, who);
        JObject? modifications = WithTemplateModifications(NormaliseModifications(copyMeta["_mod"] as JObject), templates);
        var ownProperties = new HashSet<string>(copyTo.Properties().Select(property => property.Name), StringComparer.Ordinal);

        CopyBaseValues(copyFrom, copyTo, copyMeta["_preserve"] as JObject);
        CopyTemplateRoots(templates, copyTo, ownProperties);
        if (modifications != null)
        {
            ApplyModifications(modifications, copyTo, who);
        }

        copyTo.Remove("_copy");
    }

    /// <summary>Copies of the templates the copy names: old format "_trait": {name, source}; new format "_templates": [...].</summary>
    private List<JObject> FindTemplates(JObject copyMeta, string who)
    {
        List<JObject> references = [];
        if (copyMeta["_trait"] is JObject trait)
        {
            references.Add(trait);
        }

        if (copyMeta["_templates"] is JArray named)
        {
            references.AddRange(named.OfType<JObject>());
        }

        List<JObject> templates = [];
        foreach (JObject reference in references)
        {
            JObject? template = _templates.FirstOrDefault(found =>
                string.Equals((string?)found["name"], (string?)reference["name"], StringComparison.OrdinalIgnoreCase) &&
                string.Equals((string?)found["source"], (string?)reference["source"], StringComparison.OrdinalIgnoreCase));
            if (template == null)
            {
                Warnings.Add($"{who}: template \"{FiveEToolsText.ValueText(reference["name"])}\" not found.");
            }
            else
            {
                templates.Add((JObject)template.DeepClone());
            }
        }

        return templates;
    }

    /// <summary>The copy's modifications, with those of its templates added after them.</summary>
    private static JObject? WithTemplateModifications(JObject? modifications, List<JObject> templates)
    {
        foreach (JObject template in templates)
        {
            JObject? templateModifications = NormaliseModifications(template["apply"]?["_mod"] as JObject);
            if (templateModifications == null)
            {
                continue;
            }

            modifications ??= [];
            foreach (JProperty property in templateModifications.Properties())
            {
                if (modifications[property.Name] is JArray existing)
                {
                    foreach (JToken modification in (JArray)property.Value)
                    {
                        existing.Add(modification);
                    }
                }
                else
                {
                    modifications[property.Name] = property.Value;
                }
            }
        }

        return modifications;
    }

    /// <summary>Each modification property as an array of modifications, in place.</summary>
    private static JObject? NormaliseModifications(JObject? modifications)
    {
        foreach (JProperty property in modifications?.Properties().Where(property => property.Value is not JArray).ToList() ?? [])
        {
            property.Value = new JArray(property.Value);
        }

        return modifications;
    }

    /// <summary>The base values the copy does not define; a null in the copy removes the value.</summary>
    private static void CopyBaseValues(JObject copyFrom, JObject copyTo, JObject? preserve)
    {
        foreach (JProperty property in copyFrom.Properties())
        {
            JToken? existing = copyTo[property.Name];
            if (existing != null && existing.Type == JTokenType.Null)
            {
                copyTo.Remove(property.Name);
            }
            else if (existing == null
                && (!PreserveOnly.Contains(property.Name) || (preserve != null && (preserve["*"] != null || preserve[property.Name] != null))))
            {
                copyTo[property.Name] = property.Value.DeepClone();
            }
        }
    }

    /// <summary>Template root values (never overwriting the copy's own root properties).</summary>
    private static void CopyTemplateRoots(List<JObject> templates, JObject copyTo, HashSet<string> ownProperties)
    {
        foreach (JObject root in templates.Select(template => template["apply"]?["_root"]).OfType<JObject>())
        {
            foreach (JProperty property in root.Properties().Where(property => !ownProperties.Contains(property.Name)))
            {
                copyTo[property.Name] = property.Value.DeepClone();
            }
        }
    }

    /// <summary>Variables resolved first; then normal properties, then "_" (the whole entity), then "*" (every entry list).</summary>
    private void ApplyModifications(JObject modifications, JObject copyTo, string who)
    {
        foreach (JProperty property in modifications.Properties().ToList())
        {
            property.Value = ResolveVariables(property.Value, copyTo);
        }

        foreach (JProperty property in modifications.Properties().OrderBy(property => property.Name switch { "_" => 1, "*" => 2, _ => 0 }))
        {
            var modificationInfos = (JArray)property.Value;
            try
            {
                switch (property.Name)
                {
                    case "*":
                        foreach (string entryProperty in CopyEntryProps)
                        {
                            HandleProp(copyTo, modificationInfos, entryProperty, who);
                        }

                        break;
                    case "_":
                        HandleProp(copyTo, modificationInfos, null, who);
                        break;
                    default:
                        HandleProp(copyTo, modificationInfos, property.Name, who);
                        break;
                }
            }
            catch (Exception exception)
            {
                // The data has no schema the code can trust: a modification that cannot be applied is a warning.
                Warnings.Add($"{who}: modification on \"{property.Name}\" failed — {exception.Message}");
            }
        }
    }
}
