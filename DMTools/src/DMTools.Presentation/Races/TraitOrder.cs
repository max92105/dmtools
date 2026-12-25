namespace DMTools.Presentation.Races;

/// <summary>An order of the traits list.</summary>
/// <param name="Label">What the list of choices shows.</param>
public sealed record TraitOrder(string Label)
{
    /// <summary>The order of the races, then each race's own order (the order of the PDF).</summary>
    public static readonly TraitOrder BookOrder = new("Book order");
    public static readonly TraitOrder Name = new("Name");
    public static readonly TraitOrder Cost = new("Cost");

    public static IReadOnlyList<TraitOrder> All { get; } = [BookOrder, Name, Cost];

    public override string ToString() => Label;
}
