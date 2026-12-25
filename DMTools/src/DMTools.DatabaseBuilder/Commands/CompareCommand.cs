using System.CommandLine;
using DMTools.DatabaseBuilder.Comparison;

namespace DMTools.DatabaseBuilder.Commands;

/// <summary>
/// <c>compare</c>: whether two databases hold the same content, as two builds of the shipped database should
/// (<see cref="DatabaseContent"/>); the differences are written out.
/// </summary>
internal sealed class CompareCommand : Command
{
    private const int SamplesShown = 2;

    public CompareCommand(ToolContext tool)
        : base("compare", "Tells whether two databases hold the same content (ids made by a build and dates ignored).")
    {
        var first = new Option<FileInfo>("--first") { Description = "A database.", Required = true };
        var second = new Option<FileInfo>("--second") { Description = "The database to compare it with.", Required = true };
        Options.Add(first);
        Options.Add(second);
        SetAction((parseResult, cancellationToken) =>
        {
            FileInfo firstFile = parseResult.GetRequiredValue(first);
            FileInfo secondFile = parseResult.GetRequiredValue(second);
            foreach (FileInfo file in new[] { firstFile, secondFile }.Where(file => !file.Exists))
            {
                ToolLog.DatabaseMissing(tool.Logger, file.FullName);
                return Task.FromResult(ExitCodes.Failed);
            }

            IReadOnlyList<ContentDifference> differences = ContentDifference.Between(DatabaseContent.Read(firstFile.FullName), DatabaseContent.Read(secondFile.FullName));
            Report(tool, differences);
            return Task.FromResult(differences.Count == 0 ? ExitCodes.Succeeded : ExitCodes.Failed);
        });
    }

    private static void Report(ToolContext tool, IReadOnlyList<ContentDifference> differences)
    {
        foreach (ContentDifference difference in differences)
        {
            ToolLog.CollectionDiffers(tool.Logger, difference.Collection, difference.FirstCount, difference.SecondCount, difference.OnlyInFirst.Count, difference.OnlyInSecond.Count);
            foreach (string document in difference.OnlyInFirst.Take(SamplesShown))
            {
                ToolLog.OnlyInFirst(tool.Logger, document);
            }

            foreach (string document in difference.OnlyInSecond.Take(SamplesShown))
            {
                ToolLog.OnlyInSecond(tool.Logger, document);
            }
        }

        if (differences.Count == 0)
        {
            ToolLog.SameContent(tool.Logger);
        }
    }
}
