using System.Text.RegularExpressions;

namespace DMTools.Core.Loot;

/// <summary>The coins of the books: copper, silver, electrum, gold and platinum pieces.</summary>
public static partial class Coins
{
    public const string Gold = "gp";

    /// <summary>The order coins are listed in: platinum first.</summary>
    public static readonly IReadOnlyList<string> Order = ["pp", "gp", "ep", "sp", "cp"];

    /// <summary>Every denomination, smallest first.</summary>
    public static readonly IReadOnlyList<string> All = ["cp", "sp", "ep", "gp", "pp"];

    /// <summary>What one coin is worth in gold pieces; an unknown denomination counts as gold.</summary>
    public static decimal ValueInGold(string coin) => coin.ToLowerInvariant() switch
    {
        "cp" => 0.01m,
        "sp" => 0.1m,
        "ep" => 0.5m,
        "pp" => 10m,
        _ => 1m,
    };

    /// <summary>"copper pieces"...; an unknown denomination counts as gold.</summary>
    public static string NameOf(string coin) => coin.ToLowerInvariant() switch
    {
        "cp" => "copper pieces",
        "sp" => "silver pieces",
        "ep" => "electrum pieces",
        "pp" => "platinum pieces",
        _ => "gold pieces",
    };

    /// <summary>The position of a denomination in <see cref="Order"/>; -1 for an unknown one.</summary>
    public static int PositionOf(string coin) => Order.ToList().IndexOf(coin);

    /// <summary>True for a loot table line such as "150 gp" or "3d6*10 sp".</summary>
    public static bool TryParseEntry(string name, out string dice, out string coin)
    {
        var match = CoinEntry().Match(name);
        dice = match.Success ? match.Groups["dice"].Value : "";
        coin = match.Success ? match.Groups["coin"].Value.ToLowerInvariant() : "";
        return match.Success;
    }

    [GeneratedRegex(@"^\s*(?<dice>" + DiceExpression.Pattern + @")\s*(?<coin>cp|sp|ep|gp|pp)\s*$", RegexOptions.IgnoreCase)]
    private static partial Regex CoinEntry();
}
