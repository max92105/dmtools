using Newtonsoft.Json.Linq;

namespace DMTools.Migrations.FiveETools;

/// <summary>Reads the entries of the 5e.tools data files: each file holds arrays of entries, by kind ("monster", "spell"...).</summary>
internal static class FiveEToolsFiles
{
    public static JObject Read(string file) => JObject.Parse(File.ReadAllText(file));

    /// <summary>The entries of one array of a file's content; none when it has no such array.</summary>
    public static IEnumerable<JObject> Entries(JObject content, string arrayName) => (content[arrayName] as JArray ?? []).OfType<JObject>();

    /// <summary>The entries of one array of the file; none when the file has no such array.</summary>
    public static IEnumerable<JObject> Entries(string file, string arrayName) => Entries(Read(file), arrayName);

    /// <summary>The entries of one array of each file of the folder that matches the pattern, files in ordinal order.</summary>
    public static IEnumerable<JObject> Entries(string folder, string filePattern, string arrayName) =>
        Directory.GetFiles(folder, filePattern).Order(StringComparer.Ordinal).SelectMany(file => Entries(file, arrayName));
}
