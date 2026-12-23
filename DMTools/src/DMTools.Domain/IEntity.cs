namespace DMTools.Domain;

/// <summary>Something kept in the database under its own id.</summary>
public interface IEntity
{
    /// <summary>The id, given when the entity is created; never <see cref="Guid.Empty"/>.</summary>
    Guid Id { get; }
}
