namespace DMTools.Domain;

/// <summary>A named entry of a list kept in the database (a monster type, a monster subtype...).</summary>
public sealed class LookupEntry : IEntity
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public string Name { get; set; } = "";
}
