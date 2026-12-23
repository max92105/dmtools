using System.Globalization;

namespace DMTools.Domain.Rules;

/// <summary>A number of dice of one size: 2d6.</summary>
/// <param name="Count">How many dice.</param>
/// <param name="Size">Faces of each die.</param>
public sealed record Dice(int Count, int Size)
{
    /// <summary>"2d6".</summary>
    public override string ToString() => string.Create(CultureInfo.InvariantCulture, $"{Count}d{Size}");
}
