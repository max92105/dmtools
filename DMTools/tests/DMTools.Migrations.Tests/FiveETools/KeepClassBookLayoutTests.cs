using DMTools.Domain.Classes;
using DMTools.Migrations.FiveETools;
using DMTools.Migrations.FiveETools.Mapping;
using DMTools.Migrations.FiveETools.Migrations;
using DMTools.Persistence.Documents;
using Microsoft.Extensions.Logging.Abstractions;
using Newtonsoft.Json.Linq;

namespace DMTools.Migrations.Tests.FiveETools;

/// <summary>
/// The build-only migration that gave the classes of the first import the book's layout. A database built from nothing
/// already has it, so the comparison of two builds does not reach this path. The database trims the texts it stores.
/// </summary>
public sealed class KeepClassBookLayoutTests : IDisposable
{
    private const string EditedText = "Edited in DM Tools.";

    private readonly TestDatabase _database = TestDatabase.CreateEmpty();

    [Fact]
    public void The_imported_plain_text_gets_the_book_layout_and_an_edited_text_is_kept()
    {
        JObject wizard = Wizard();
        CharacterClass plain = FiveEToolsClassMapper.MapClass(wizard, bookText: false);
        CharacterClass book = FiveEToolsClassMapper.MapClass(wizard, bookText: true);
        Subclass plainSubclass = FiveEToolsClassMapper.MapSubclass(Evocation(wizard), plain, bookText: false);
        Subclass bookSubclass = FiveEToolsClassMapper.MapSubclass(Evocation(wizard), plain, bookText: true);
        plain.Features = [plain.Features[0] with { Description = EditedText }, .. plain.Features.Skip(1)];
        _database.Connection.Write(database =>
        {
            database.CharacterClasses().Insert(plain);
            database.Subclasses().Insert(plainSubclass);
            new KeepClassBookLayout().Up(database, NullLogger.Instance);
        });

        CharacterClass stored = _database.Connection.Read(database => database.CharacterClasses().FindById(plain.Id));
        Subclass storedSubclass = _database.Connection.Read(database => database.Subclasses().FindById(plainSubclass.Id));
        Assert.NotEqual(plain.Description, book.Description);
        Assert.Equal(book.Description.Trim(), stored.Description);
        Assert.Equal(EditedText, stored.Features[0].Description);
        Assert.Equal(book.Features.Skip(1).Select(feature => feature.Description.Trim()), stored.Features.Skip(1).Select(feature => feature.Description));
        Assert.Equal(bookSubclass.Features.Select(feature => feature.Description.Trim()), storedSubclass.Features.Select(feature => feature.Description));
        Assert.Equal(bookSubclass.Description.Trim(), storedSubclass.Description);
    }

    public void Dispose() => _database.Dispose();

    private static JObject Wizard()
    {
        string folder = FiveEToolsDataFolder.Find("5etools - Classes", "DMTOOLS_CLASSES_PATH");
        return ((JArray)JObject.Parse(File.ReadAllText(Path.Combine(folder, "class-wizard.json")))["class"]!)
            .OfType<JObject>().First(found => (string?)found["source"] == "PHB");
    }

    private static JObject Evocation(JObject wizard) =>
        ((JArray)wizard["subclasses"]!).OfType<JObject>()
            .First(subclass => ((string?)subclass["name"] ?? "").Contains("Evocation", StringComparison.Ordinal));
}
