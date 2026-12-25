using DMTools.Core.Persistence;
using DMTools.Domain.Feats;
using DMTools.Persistence;
using DMTools.TestKit;
using Microsoft.Extensions.DependencyInjection;

namespace DMTools.Presentation.Tests.Feats;

/// <summary>The feat editor on a copy of the shipped database: the imported feats as the user will open them.</summary>
public sealed class FeatEditorOnTheRealDatabaseTests : IDisposable
{
    private readonly TemporaryFile _database = ShippedDatabase.CreateCopy();
    private readonly ServiceProvider _persistence;
    private readonly IFeatRepository _feats;

    public FeatEditorOnTheRealDatabaseTests()
    {
        _persistence = new ServiceCollection()
            .AddPersistence(new DatabaseLocation(_database.Path, ShippedDatabase.Path))
            .BuildServiceProvider();
        _feats = _persistence.GetRequiredService<IFeatRepository>();
    }

    [Fact]
    public async Task Every_shipped_feat_opens_unchanged_with_its_preview()
    {
        using var harness = new FeatsHarness(_feats);
        IReadOnlyList<Feat> all = harness.List.Feats;
        Assert.NotEmpty(all);

        foreach (Feat feat in all)
        {
            harness.List.SelectedFeat = feat;
            await harness.List.EditCommand.ExecuteAsync(null);

            Assert.False(harness.Editor.IsDirty, feat.Name + " opens as changed.");
            Assert.Contains("preview-sheet", harness.Editor.Preview.Html, StringComparison.Ordinal);
            Assert.True(await harness.Navigation.GoBackAsync());
        }
    }

    [Fact]
    public async Task A_shipped_feat_renamed_and_saved_changes_only_its_name()
    {
        using var harness = new FeatsHarness(_feats);
        Feat before = harness.List.Feats.First(feat => feat.Description.Length > 0);
        harness.List.SelectedFeat = before;
        await harness.List.EditCommand.ExecuteAsync(null);

        harness.Editor.FeatName = before.Name + " Revised";
        harness.Dialogs.Confirmations.Enqueue(true);
        await harness.Editor.SaveCommand.ExecuteAsync(null);

        Feat after = _feats.GetAll().Single(feat => feat.Id == before.Id);
        Assert.Equal(before.Name + " Revised", after.Name);
        Assert.Equal((before.Source, before.Prerequisite, before.AbilityIncrease, before.Description),
            (after.Source, after.Prerequisite, after.AbilityIncrease, after.Description));
    }

    public void Dispose()
    {
        _persistence.Dispose();
        _database.Dispose();
    }
}
