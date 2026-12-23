using LiteDB;
using Microsoft.Extensions.Logging;

namespace DMTools.Migrations.Migrations;

/// <summary>
/// Gives the monsters made before their statistics were structured their armor class entry, speeds, senses and damage
/// modifiers, read from their old text fields (<see cref="MonsterStatisticsBackfill"/>). DM Tools 1.x did this at every
/// start.
/// </summary>
public sealed partial class StructureOldMonsterStatistics : Migration
{
    public override long Version => 1794788100;

    public override string Description => "Structured armor class, speeds, senses and damage modifiers for old monsters";

    public override void Up(ILiteDatabase database, ILogger logger)
    {
        int completed = MonsterStatisticsBackfill.Apply(database);
        LogCompleted(logger, completed);
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Old monsters: {Completed} given structured statistics")]
    private static partial void LogCompleted(ILogger logger, int completed);
}
