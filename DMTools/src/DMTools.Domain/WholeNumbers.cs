namespace DMTools.Domain;

/// <summary>
/// The range of the whole numbers DM Tools keeps (hit points, armor class, initiative, bonuses...): DM Tools 1.x's 16
/// bits. Every number 1.x stored fits, so a number opened in a box is never changed by being opened; monster archives
/// write numbers that way; and damage or healing added to one cannot overflow.
/// </summary>
public static class WholeNumbers
{
    public const int Min = short.MinValue;

    public const int Max = short.MaxValue;
}
