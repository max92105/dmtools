using System.Globalization;

namespace DMTools.Domain.Rules;

/// <summary>Ordinal numbers as the books write them: 1st, 2nd, 3rd, 4th... 11th, 12th, 13th... 21st.</summary>
public static class Ordinal
{
    public static string Of(int number) => number.ToString(CultureInfo.InvariantCulture) + SuffixOf(number);

    private static string SuffixOf(int number)
    {
        if (number % 100 is 11 or 12 or 13)
        {
            return "th";
        }

        return (number % 10) switch
        {
            1 => "st",
            2 => "nd",
            3 => "rd",
            _ => "th",
        };
    }
}
