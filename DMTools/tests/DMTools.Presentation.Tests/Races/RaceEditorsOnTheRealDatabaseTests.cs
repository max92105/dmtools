using DMTools.Core.Persistence;
using DMTools.Persistence;
using DMTools.Presentation.Races;
using DMTools.TestKit;
using Microsoft.Extensions.DependencyInjection;

namespace DMTools.Presentation.Tests.Races;

/// <summary>The race and trait editors on a copy of the shipped database: the imported races as the user will open them.</summary>
public sealed class RaceEditorsOnTheRealDatabaseTests : IDisposable
{
    private readonly TemporaryFile _database = ShippedDatabase.CreateCopy();
    private readonly ServiceProvider _persistence;

    public RaceEditorsOnTheRealDatabaseTests() =>
        _persistence = new ServiceCollection()
            .AddPersistence(new DatabaseLocation(_database.Path, ShippedDatabase.Path))
            .BuildServiceProvider();

    [Fact]
    public async Task Every_shipped_race_and_trait_opens_unchanged_with_its_preview()
    {
        using var harness = new RacesHarness(_persistence.GetRequiredService<IRaceRepository>());
        RacesViewModel page = harness.Page;
        Assert.True(page.RaceEntries.Count > 1);

        foreach (RaceListEntry entry in page.RaceEntries.ToList())
        {
            harness.ShowRace(entry.Name);
            if (!entry.IsCommon)
            {
                await page.EditRaceCommand.ExecuteAsync(null);
                Assert.False(harness.RaceEditor.IsDirty, entry.Name + " opens as changed.");
                Assert.True(await harness.Navigation.GoBackAsync());
            }

            foreach (TraitRow row in page.Traits.ToList())
            {
                await page.EditTraitCommand.ExecuteAsync(row);
                Assert.False(harness.TraitEditor.IsDirty, row.Name + " opens as changed.");
                Assert.Contains("trait-table", harness.TraitEditor.Preview.Html, StringComparison.Ordinal);
                Assert.True(await harness.Navigation.GoBackAsync());
            }
        }
    }

    public void Dispose()
    {
        _persistence.Dispose();
        _database.Dispose();
    }
}
