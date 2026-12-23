using System.CommandLine;
using DMTools.DatabaseBuilder.SqliteImport;
using DMTools.Persistence;

namespace DMTools.DatabaseBuilder.Commands;

/// <summary><c>import-sqlite</c>: copies the content of an old SQLite-based DM Tools database.</summary>
internal sealed class ImportSqliteCommand : Command
{
    public ImportSqliteCommand(ToolContext tool)
        : base("import-sqlite", "Copies the monsters and player characters of a database of the old SQLite-based DM Tools.")
    {
        var source = new Option<FileInfo>("--source") { Description = "The SQLite database to read.", Required = true };
        var database = new DatabaseOption();
        Options.Add(source);
        Options.Add(database);
        SetAction(parseResult =>
        {
            FileInfo sourceFile = parseResult.GetRequiredValue(source);
            if (!sourceFile.Exists)
            {
                ToolLog.DatabaseMissing(tool.Logger, sourceFile.FullName);
                return ExitCodes.Failed;
            }

            if (database.ExistingDatabase(parseResult, tool.Logger) is not { } target)
            {
                return ExitCodes.Failed;
            }

            var importer = new SqliteImporter(sourceFile.FullName, tool.Logger);
            new DatabaseConnection(target.FullName).Write(importer.ImportInto);
            return ExitCodes.Succeeded;
        });
    }
}
