namespace DMTools.Domain.Loot;

/// <summary>How many of something a treasure row gives: "2d6" gems of "50" gp, "1d4" rolls on table "B".</summary>
public sealed record TreasureRoll
{
    /// <summary>The value in gp of gems or art objects, or the letter of a magic item table.</summary>
    public string Type { get; init; } = "";

    /// <summary>Dice: "2d6", "1".</summary>
    public string Amount { get; init; } = "";
}
