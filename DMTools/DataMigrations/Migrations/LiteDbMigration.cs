using LiteDB;

namespace DatabaseCreationTool.Migrations
{
    /// <summary>
    /// A change to the DM Tools database. Every change of data or data structure is a migration: DM Tools applies the new
    /// ones to each user's database when it starts, and the DatabaseCreationTool applies them to the database shipped with
    /// the app (see README.md). Rules for a migration that ships:
    /// <list type="bullet">
    /// <item>It brings everything it needs: its data is embedded in this assembly (Homebrew/*.json), never read from a
    /// file on disk.</item>
    /// <item>It adds new data and new structure. It never overwrites what the user may have changed: a record already in the
    /// database is updated only while it is still exactly as a migration left it (compare with the previous version of the
    /// data, as Migration_1794787800 does).</item>
    /// <item>It can run on any database: one where its data is already there does nothing.</item>
    /// </list>
    /// </summary>
    public abstract class LiteDbMigration
    {
        public abstract long Version { get; }
        public abstract string Description { get; }

        /// <summary>
        /// True for a migration that reads source files on disk (the 5e.tools folders): only the DatabaseCreationTool runs
        /// it, to build the shipped database. DM Tools skips it, and does not record it as applied.
        /// </summary>
        public virtual bool NeedsSourceFiles => false;

        public abstract void Up(LiteDatabase db);
        public abstract void Down(LiteDatabase db);
    }
}
