using DMTools.Domain.Feats;
using DMTools.Migrations.Homebrew;
using DMTools.Persistence.Documents;
using LiteDB;
using Microsoft.Extensions.Logging;

namespace DMTools.Migrations.Migrations;

/// <summary>
/// Brings the homebrew feats added by <see cref="AddHomebrewRuleset"/> up to date with Homebrew/feats.json: corrected
/// wording, one benefit per line, two renamed feats. A feat is updated only while it is still exactly as
/// <see cref="AddHomebrewRuleset"/> added it (Homebrew/Previous/feats-1794787700.json): a feat edited since is kept.
/// </summary>
public sealed partial class CorrectHomebrewFeats : Migration
{
    private static readonly Dictionary<string, string> NewNameOf = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Improve Synthesis"] = "Improved Synthesis",
        ["Advanced Characteristics: Saints"] = "Advanced Characteristics: Saint",
    };

    public override long Version => 1794787800;

    public override string Description => "Homebrew feats: corrected wording and formatting";

    public override void Up(ILiteDatabase database, ILogger logger)
    {
        Dictionary<string, HomebrewFeat> corrected = HomebrewData.Feats().ToDictionary(feat => feat.Name, StringComparer.OrdinalIgnoreCase);
        List<Feat> homebrew = [.. database.Feats().Find(feat => feat.Source == AddHomebrewRuleset.HomebrewSource)];
        int updated = 0, upToDate = 0;
        List<string> keptAsEdited = [];

        foreach (HomebrewFeat original in HomebrewData.FeatsOf1794787700())
        {
            string newName = NewNameOf.GetValueOrDefault(original.Name, original.Name);
            Feat? feat = homebrew.Find(candidate => string.Equals(candidate.Name, original.Name, StringComparison.OrdinalIgnoreCase));
            if (feat is null || !corrected.TryGetValue(newName, out HomebrewFeat? correction))
            {
                continue;
            }

            if (IsSame(feat, correction))
            {
                upToDate++;
            }
            else if (!IsSame(feat, original))
            {
                keptAsEdited.Add(feat.Name);
            }
            else
            {
                Correct(database, feat.Id, correction);
                updated++;
            }
        }

        LogCorrected(logger, updated, upToDate, keptAsEdited);
    }

    private static bool IsSame(Feat feat, HomebrewFeat homebrew) =>
        string.Equals(feat.Name, homebrew.Name, StringComparison.OrdinalIgnoreCase)
        && StoredText.AreSame(feat.Prerequisite, homebrew.Prerequisite)
        && StoredText.AreSame(feat.AbilityIncrease, homebrew.AbilityIncrease)
        && StoredText.AreSame(feat.Description, homebrew.Description);

    private static void Correct(ILiteDatabase database, Guid featId, HomebrewFeat correction) =>
        StoredDocuments.SetFields(database, CollectionNames.Feats, featId, new Dictionary<string, BsonValue>
        {
            [nameof(Feat.Name)] = correction.Name,
            [nameof(Feat.Prerequisite)] = correction.Prerequisite ?? "",
            [nameof(Feat.AbilityIncrease)] = correction.AbilityIncrease ?? "",
            [nameof(Feat.Description)] = correction.Description,
        });

    [LoggerMessage(Level = LogLevel.Information, Message = "Homebrew feats: {Updated} corrected, {UpToDate} already up to date; edited in DM Tools and kept: {Kept}")]
    private static partial void LogCorrected(ILogger logger, int updated, int upToDate, IReadOnlyList<string> kept);
}
