using DMTools.Domain.Feats;
using DMTools.Persistence.Documents;
using DMTools.Persistence.Tests.Legacy;
using DMTools.TestKit;
using DMTools.TestKit.Databases;
using LiteDB;

namespace DMTools.Persistence.Tests.Documents;

/// <summary>
/// The domain entities read and write every document as it is stored: nothing is lost or changed, apart from the
/// values DM Tools 1.x computed and stored by accident.
/// </summary>
[Collection(UsesDmTools1UserDatabase.Name)]
public sealed class DocumentMappingTests(DmTools1UserDatabase userDatabase)
{
    // Read-only properties of DM Tools 1.x objects, which LiteDB stored: computed again from the other fields.
    private static readonly HashSet<string> ComputedByDmTools1 = ["InternalState", "Modifier", "Display", "DiceNotation", "HpPercent"];

    // Screen-only values DM Tools 1.x stored along: the skill editor's skill (its type name, name and ability shown),
    // the initiative tracker's "apply" box.
    private static readonly HashSet<string> ScreenOnlyFields =
        ["skills._type", "skills.Name", "skills.AbilityKey", "skills.DefaultModifier", "skills.AbilityModifierValue", "activeInitiative.ApplyValue"];

    // Fields DM Tools 1.x does not know, added by the new code with a default: an encounter line's place (it ignores it).
    private static readonly HashSet<string> AddedByTheNewCode = ["encounterEntries.SortOrder"];

    [Fact]
    public void Every_document_of_the_shipped_database_survives_a_round_trip()
    {
        using TemporaryFile copy = ShippedDatabase.CreateCopy();
        using ILiteDatabase database = new DatabaseConnection(copy.Path).Open();

        Assert.Empty(DocumentRoundTrip.Differences(database, ComputedByDmTools1));
    }

    [Fact]
    public void Every_document_of_a_DM_Tools_1_user_database_survives_a_round_trip()
    {
        using TemporaryFile copy = userDatabase.CreateCopy();
        using ILiteDatabase database = new DatabaseConnection(copy.Path).Open();

        Assert.Empty(DocumentRoundTrip.Differences(database, new HashSet<string>(ComputedByDmTools1.Concat(ScreenOnlyFields).Concat(AddedByTheNewCode))));
    }

    [Fact]
    public void Every_collection_of_the_shipped_database_has_an_entity()
    {
        using TemporaryFile copy = ShippedDatabase.CreateCopy();
        using ILiteDatabase database = new DatabaseConnection(copy.Path).Open();
        HashSet<string> mapped = [.. DocumentRoundTrip.MappedCollections(database).Select(collection => collection.Name)];

        Assert.DoesNotContain(database.GetCollectionNames(), name => name != MigrationRecordsCollection && !mapped.Contains(name));
    }

    [Fact]
    public void Null_text_in_a_document_reads_as_empty_text()
    {
        using TemporaryFile file = TemporaryFile.Create(".db");
        using ILiteDatabase database = new DatabaseConnection(file.Path).Open();
        database.GetCollection("feats").Insert(new BsonDocument { ["_id"] = Guid.NewGuid(), ["Name"] = "Alert", ["Prerequisite"] = BsonValue.Null });

        Feat feat = Assert.Single(database.Feats().FindAll());

        Assert.Equal("", feat.Prerequisite);
        Assert.Equal("", feat.Description);
    }

    // Owned by the migrations: the list of applied migrations, not an entity.
    private const string MigrationRecordsCollection = "_migrations";
}
