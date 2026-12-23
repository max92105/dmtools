using System.Text.Json;

namespace DMTools.Migrations.Homebrew;

/// <summary>The homebrew ruleset's data, embedded in this assembly (the Homebrew folder).</summary>
internal static class HomebrewData
{
    private const string ResourcePrefix = "DMTools.Migrations.Homebrew.";

    private static readonly JsonSerializerOptions Options = new() { PropertyNameCaseInsensitive = false };

    public static IReadOnlyList<HomebrewFeat> Feats() => Read<HomebrewFeat>("feats.json");

    /// <summary>The feats as migration 1794787700 added them.</summary>
    public static IReadOnlyList<HomebrewFeat> FeatsOf1794787700() => Read<HomebrewFeat>("Previous.feats-1794787700.json");

    public static IReadOnlyList<HomebrewHouseRule> HouseRules() => Read<HomebrewHouseRule>("house-rules.json");

    public static IReadOnlyList<HomebrewPotion> Potions() => Read<HomebrewPotion>("potions.json");

    public static IReadOnlyList<HomebrewRace> Races() => Read<HomebrewRace>("races.json");

    /// <summary>The races and traits as migration 1794787700 added them.</summary>
    public static IReadOnlyList<HomebrewRace> RacesOf1794787700() => Read<HomebrewRace>("Previous.races-1794787700.json");

    private static List<T> Read<T>(string resourceName)
    {
        using Stream stream = typeof(HomebrewData).Assembly.GetManifestResourceStream(ResourcePrefix + resourceName)
            ?? throw new InvalidOperationException($"The embedded file Homebrew/{resourceName} is missing.");
        return JsonSerializer.Deserialize<List<T>>(stream, Options)
            ?? throw new InvalidOperationException($"The embedded file Homebrew/{resourceName} is empty.");
    }
}
