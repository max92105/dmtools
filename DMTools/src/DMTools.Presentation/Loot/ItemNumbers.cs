using System.Globalization;

namespace DMTools.Presentation.Loot;

/// <summary>An item's value (gp) and weight (lb) as typed and shown: "12.5" or "12,5" (the decimal mark), never a thousands mark.</summary>
public static class ItemNumbers
{
    /// <summary>Empty is no number (unknown); otherwise a number of 0 or more.</summary>
    /// <returns>Whether the text is empty or such a number.</returns>
    public static bool TryParse(string typed, out decimal? number)
    {
        ArgumentNullException.ThrowIfNull(typed);
        number = null;
        string text = typed.Trim().Replace(" ", "", StringComparison.Ordinal).Replace(',', '.');
        if (text.Length == 0)
        {
            return true;
        }

        if (!decimal.TryParse(text, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out decimal value))
        {
            return false;
        }

        number = value;
        return true;
    }

    /// <summary>"12.5", "0.075"; empty for no number.</summary>
    public static string Text(decimal? number) => number?.ToString("0.####", CultureInfo.InvariantCulture) ?? "";
}
