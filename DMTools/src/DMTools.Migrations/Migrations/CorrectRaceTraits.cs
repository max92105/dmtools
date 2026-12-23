using DMTools.Domain.Races;
using DMTools.Migrations.Homebrew;
using DMTools.Persistence.Documents;
using LiteDB;
using Microsoft.Extensions.Logging;

namespace DMTools.Migrations.Migrations;

/// <summary>
/// Brings the Race Points traits added by <see cref="AddHomebrewRuleset"/> up to date with Homebrew/races.json:
/// corrected wording, spell names in italics, two renamed traits. Both files list the same races and traits in the
/// same order. A trait is updated only while it is still exactly as <see cref="AddHomebrewRuleset"/> added it
/// (Homebrew/Previous/races-1794787700.json): a trait edited since is kept.
/// </summary>
public sealed partial class CorrectRaceTraits : Migration
{
    private const string CommonTraitsName = "Common";

    public override long Version => 1794787900;

    public override string Description => "Race Points traits: corrected wording and formatting";

    public override void Up(ILiteDatabase database, ILogger logger)
    {
        List<Race> races = [.. database.Races().FindAll()];
        List<RaceTrait> traits = [.. database.RaceTraits().FindAll()];
        var outcome = new Outcome();

        foreach ((HomebrewRace original, HomebrewRace correction) in HomebrewData.RacesOf1794787700().Zip(HomebrewData.Races()))
        {
            if (original.Name != correction.Name)
            {
                continue;
            }

            Guid? raceId = original.IsCommonTraits ? Guid.Empty : races.Find(race => string.Equals(race.Name, original.Name, StringComparison.OrdinalIgnoreCase))?.Id;
            List<RaceTrait> traitsOfRace = raceId is { } id ? traits.FindAll(trait => trait.RaceId == id) : [];
            CorrectTraits(database, original, correction, traitsOfRace, outcome);
        }

        LogCorrected(logger, outcome.Updated, outcome.UpToDate, outcome.KeptAsEdited);
    }

    private static void CorrectTraits(ILiteDatabase database, HomebrewRace original, HomebrewRace correction, List<RaceTrait> traitsOfRace, Outcome outcome)
    {
        foreach ((HomebrewRaceTrait originalTrait, HomebrewRaceTrait correctedTrait) in original.Traits.Zip(correction.Traits))
        {
            if (traitsOfRace.Exists(trait => !outcome.Corrected.Contains(trait.Id) && IsSame(trait, correctedTrait) && !IsSame(trait, originalTrait)))
            {
                outcome.UpToDate++;
                continue;
            }

            RaceTrait? unchanged = traitsOfRace.Find(trait => !outcome.Corrected.Contains(trait.Id) && IsSame(trait, originalTrait));
            if (unchanged is null)
            {
                if (traitsOfRace.Exists(trait => trait.Name == originalTrait.Name))
                {
                    outcome.KeptAsEdited.Add((original.Name ?? CommonTraitsName) + ": " + originalTrait.Name);
                }

                continue;
            }

            StoredDocuments.SetFields(database, CollectionNames.RaceTraits, unchanged.Id, new Dictionary<string, BsonValue>
            {
                [nameof(RaceTrait.Name)] = correctedTrait.Name,
                [nameof(RaceTrait.Cost)] = correctedTrait.Cost,
                [nameof(RaceTrait.Description)] = correctedTrait.Description,
            });
            outcome.Corrected.Add(unchanged.Id);
            outcome.Updated++;
        }
    }

    private static bool IsSame(RaceTrait trait, HomebrewRaceTrait homebrew) =>
        trait.Name == homebrew.Name && trait.Cost == homebrew.Cost && StoredText.AreSame(trait.Description, homebrew.Description);

    private sealed class Outcome
    {
        public HashSet<Guid> Corrected { get; } = [];

        public List<string> KeptAsEdited { get; } = [];

        public int Updated { get; set; }

        public int UpToDate { get; set; }
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Race Points traits: {Updated} corrected, {UpToDate} already up to date; edited in DM Tools and kept: {Kept}")]
    private static partial void LogCorrected(ILogger logger, int updated, int upToDate, IReadOnlyList<string> kept);
}
