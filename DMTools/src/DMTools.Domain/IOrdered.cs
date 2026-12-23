namespace DMTools.Domain;

/// <summary>An entity shown in an order the user chooses.</summary>
public interface IOrdered
{
    /// <summary>Position in its list (0 first).</summary>
    int SortOrder { get; set; }
}
