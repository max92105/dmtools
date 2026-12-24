using DMTools.Core.Monsters;
using DMTools.Core.Tests.Fakes;
using DMTools.Domain;
using DMTools.Domain.Monsters;

namespace DMTools.Core.Tests.Monsters;

public class MonsterArchiveTests
{
    private readonly InMemoryMonsterRepository _monsters = new();
    private readonly InMemoryMonsterTypeRepository _types = new();

    [Fact]
    public void Imported_monsters_are_added_as_new_monsters()
    {
        IReadOnlyList<Monster> imported = Import(RecordedArchive.DmTools11);

        Assert.Equal(["Goblin", "Lich"], imported.Select(monster => monster.Name));
        Assert.Equal(2, _monsters.GetAll().Count);
        Assert.NotNull(_monsters.FindStatBlock(imported[0].Id));
    }

    [Fact]
    public void A_type_takes_the_casing_of_the_list()
    {
        _types.Types.Add(new LookupEntry { Name = "humanoid" });

        Monster goblin = Import(RecordedArchive.DmTools11)[0];

        Assert.Equal("humanoid", goblin.Type);
        Assert.Single(_types.Types, type => type.Name.Equals("humanoid", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void A_type_or_subtype_the_lists_lack_is_added_once()
    {
        Import(RecordedArchive.DmTools11);

        Assert.Equal(["Humanoid", "Undead"], _types.Types.Select(type => type.Name).Order(StringComparer.Ordinal));
        Assert.Equal(["Goblinoid"], _types.Subtypes.Select(subtype => subtype.Name));
    }

    [Fact]
    public void An_exported_monster_imports_again()
    {
        IReadOnlyList<Monster> imported = Import(RecordedArchive.DmTools11);
        var archive = new MonsterArchive(_monsters, _types);
        using var exported = new MemoryStream();

        int written = archive.Export([imported[0].Id, Guid.NewGuid()], exported);
        exported.Position = 0;
        Monster copy = Assert.Single(archive.Import(exported));

        Assert.Equal(1, written);
        Assert.Equal("Goblin", copy.Name);
        Assert.NotEqual(imported[0].Id, copy.Id);
    }

    [Fact]
    public void A_number_too_large_for_DM_Tools_1_imports_nothing()
    {
        var monster = new Monster { Name = "Huge", HitPoints = 40_000 };
        using var archive = new MemoryStream();
        Core.Monsters.Archive.MonsterArchiveFormat.Write(archive, [new MonsterStatBlock(monster)]);
        archive.Position = 0;

        var exception = Assert.Throws<InvalidDataException>(() => new MonsterArchive(_monsters, _types).Import(archive));

        Assert.Contains("Huge: hit points (40000)", exception.Message, StringComparison.Ordinal);
        Assert.Empty(_monsters.GetAll());
    }

    [Fact]
    public void An_archive_without_monsters_imports_nothing()
    {
        using var archive = new MemoryStream();
        Core.Monsters.Archive.MonsterArchiveFormat.Write(archive, []);
        archive.Position = 0;

        Assert.Throws<InvalidDataException>(() => new MonsterArchive(_monsters, _types).Import(archive));
        Assert.Empty(_types.Types);
    }

    private IReadOnlyList<Monster> Import(string archiveName)
    {
        using FileStream archive = RecordedArchive.Open(archiveName);
        return new MonsterArchive(_monsters, _types).Import(archive);
    }
}
