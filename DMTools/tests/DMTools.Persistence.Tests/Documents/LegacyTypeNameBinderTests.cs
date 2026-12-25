using DMTools.Domain.Monsters;
using DMTools.Persistence.Documents;
using LiteDB;

namespace DMTools.Persistence.Tests.Documents;

/// <summary>
/// DM Tools 1.x's skill editor saved its screen object, so LiteDB stored its type name: such documents stay in users'
/// databases for good, and must read as skills.
/// </summary>
public sealed class LegacyTypeNameBinderTests : IDisposable
{
    private readonly TemporaryDatabase _database = TemporaryDatabase.CreateEmpty();

    [Fact]
    public void A_skill_saved_by_the_skill_editor_of_DM_Tools_1_reads_as_a_monster_skill()
    {
        Guid monsterId = Guid.NewGuid();
        _database.Connection.Write(database => database.GetCollection(CollectionNames.MonsterSkills).Insert(new BsonDocument
        {
            ["_id"] = Guid.NewGuid(),
            ["_type"] = "Data.VirtualObject.DisplaySkill, Data",
            ["MonsterId"] = monsterId,
            ["SkillTypeId"] = Skills.Stealth.Id,
            ["Save"] = 6,
            ["Name"] = "Stealth",
        }));

        MonsterSkill skill = _database.Connection.Read(database => database.MonsterSkills().FindAll().Single());

        Assert.Equal((monsterId, Skills.Stealth.Id, 6), (skill.MonsterId, skill.SkillId, skill.Bonus));
    }

    public void Dispose() => _database.Dispose();
}
