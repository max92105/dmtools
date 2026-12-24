namespace DMTools.Domain.HouseRules;

/// <summary>
/// A house rule: a title and a text. In the text, a line starting with "##" is a sub-heading and consecutive lines
/// holding "|" make a table whose first line is the header (DMTools.Core RuleText).
/// </summary>
public sealed class HouseRule : IEntity, IOrdered
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public string Title { get; set; } = "";

    public string Content { get; set; } = "";

    /// <summary>Position in the list (0 first).</summary>
    public int SortOrder { get; set; }
}
