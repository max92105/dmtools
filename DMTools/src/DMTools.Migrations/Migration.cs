using LiteDB;
using Microsoft.Extensions.Logging;

namespace DMTools.Migrations;

/// <summary>
/// A change of the DM Tools database. Every change of data or data structure is a migration, applied once to each
/// database and recorded in it (rules in README.md):
/// <list type="bullet">
/// <item>it brings its own data (embedded), never reading files on disk (except the build-only 5e.tools imports);</item>
/// <item>it adds data and structure, and updates a record only while it is still exactly as a migration left it, so a
/// user's edits are never overwritten;</item>
/// <item>it can run on any database: where its data is already there, it does nothing.</item>
/// </list>
/// </summary>
public abstract class Migration
{
    /// <summary>Orders the migrations; recorded in each database where it is applied, so it never changes.</summary>
    public abstract long Version { get; }

    /// <summary>What it changes, in a few words (also recorded).</summary>
    public abstract string Description { get; }

    /// <summary>
    /// Makes the change. It runs in a transaction with its record: if it throws, nothing of it is kept and it stays
    /// pending.
    /// </summary>
    /// <param name="database">The database, opened by DMTools.Persistence (its document mapping applies).</param>
    /// <param name="logger">Where to report what it did.</param>
    public abstract void Up(ILiteDatabase database, ILogger logger);
}
