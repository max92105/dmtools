using System.Globalization;

namespace DMTools.Presentation.Loot;

/// <summary>How the Loot Generator writes amounts, as DM Tools 1.x does.</summary>
public static class LootText
{
    /// <summary>The largest number of rolls of one click.</summary>
    public const int MaxCount = 100;

    /// <summary>"1,250 gp", "0.5 gp".</summary>
    public static string Gold(decimal gp) => gp.ToString("#,0.##", CultureInfo.InvariantCulture) + " gp";

    /// <summary>"0.075 lb.".</summary>
    public static string Pounds(decimal weight) => weight.ToString("0.####", CultureInfo.InvariantCulture) + " lb.";

    /// <summary>A count typed in a box, brought into 1 to 100 (not a number: 1).</summary>
    public static int Count(string typed) =>
        int.TryParse(typed.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out int count) ? Math.Clamp(count, 1, MaxCount) : 1;

    /// <summary>"3 items", "1 item".</summary>
    public static string Counted(int count, string word) => count == 1 ? $"1 {word}" : $"{count} {word}s";
}
