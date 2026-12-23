namespace DMTools.Migrations.Running;

/// <summary>A migration applied to a database (collection "_migrations", as DM Tools has always kept it).</summary>
public sealed class MigrationRecord
{
    /// <summary>Numbered by LiteDB.</summary>
    public int Id { get; set; }

    public long Version { get; set; }

    public string Description { get; set; } = "";

    public DateTime AppliedOn { get; set; }
}
