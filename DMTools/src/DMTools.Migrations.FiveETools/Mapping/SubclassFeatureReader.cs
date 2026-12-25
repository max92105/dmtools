using DMTools.Domain.Classes;
using Newtonsoft.Json.Linq;

namespace DMTools.Migrations.FiveETools.Mapping;

/// <summary>
/// Reads the groups of a 5e.tools subclass's features. Group N is gained at the class's Nth "gain subclass feature"
/// level; the first group holds the subclass introduction and its first features. A named entry starts a feature,
/// and the unnamed text after it goes on with that feature.
/// </summary>
/// <param name="render">Renders an entry to text (plain or book).</param>
/// <param name="unnamedFeatureName">The name of a feature whose text comes before any named entry of its group.</param>
/// <param name="gainLevels">The class levels that gain a subclass feature, in order.</param>
internal sealed class SubclassFeatureReader(Func<JToken?, string> render, string unnamedFeatureName, IReadOnlyList<int> gainLevels)
{
    private ClassFeature? _current;

    /// <summary>The subclass introduction, a paragraph per item.</summary>
    public List<string> Description { get; } = [];

    public List<ClassFeature> Features { get; } = [];

    public void Read(JArray groups)
    {
        for (int group = 0; group < groups.Count; group++)
        {
            ReadGroup(FiveEToolsText.ArrayOf(groups[group]), group);
        }
    }

    private void ReadGroup(JArray parts, int group)
    {
        int level = gainLevels.Count == 0 ? 1 : gainLevels[Math.Min(group, gainLevels.Count - 1)];
        _current = null;
        foreach (JObject part in parts.OfType<JObject>())
        {
            // A named object after the first group is a feature in itself.
            if (part["name"] != null && group > 0)
            {
                Add(new ClassFeature { Level = level, Name = FiveEToolsText.StripTags((string?)part["name"]), Description = render(part["entries"]) });
                continue;
            }

            foreach (JToken child in FiveEToolsText.ArrayOf(part["entries"]))
            {
                ReadChild(child, group, level);
            }
        }
    }

    private void ReadChild(JToken child, int group, int level)
    {
        if (child is JObject named && named["name"] != null)
        {
            Add(new ClassFeature
            {
                Level = level,
                Name = FiveEToolsText.StripTags((string?)named["name"]),
                Description = render(named["entries"] ?? named["items"] ?? named["entry"]),
            });
            return;
        }

        string text = render(child);
        if (text.Length == 0)
        {
            return;
        }

        if (_current != null)
        {
            _current = _current with { Description = string.IsNullOrEmpty(_current.Description) ? text : _current.Description + "\n" + text };
            Features[^1] = _current;
        }
        else if (group == 0)
        {
            Description.Add(text);
        }
        else
        {
            Add(new ClassFeature { Level = level, Name = unnamedFeatureName, Description = text });
        }
    }

    private void Add(ClassFeature feature)
    {
        _current = feature;
        Features.Add(feature);
    }
}
