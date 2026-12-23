using System.Reflection;

namespace DMTools.Migrations.Running;

/// <summary>Finds the migrations of assemblies: every concrete <see cref="Migration"/> with a parameterless constructor.</summary>
public static class MigrationCatalog
{
    /// <summary>The migrations shipped with DM Tools (this assembly).</summary>
    public static IReadOnlyList<Migration> Shipped() => In(typeof(Migration).Assembly);

    /// <summary>The migrations of <paramref name="assemblies"/>.</summary>
    public static IReadOnlyList<Migration> In(params IEnumerable<Assembly> assemblies) =>
        [.. assemblies
            .SelectMany(assembly => assembly.GetTypes())
            .Where(type => type is { IsClass: true, IsAbstract: false } && type.IsSubclassOf(typeof(Migration)))
            .Select(type => (Migration)Activator.CreateInstance(type)!)];
}
