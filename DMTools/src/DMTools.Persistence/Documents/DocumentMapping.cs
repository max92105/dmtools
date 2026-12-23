using System.Reflection;
using DMTools.Domain.Combat;
using DMTools.Domain.Monsters;
using LiteDB;

namespace DMTools.Persistence.Documents;

/// <summary>
/// How entities are written to and read from documents. The documents keep the field names DM Tools has always used,
/// so a few domain properties map to an older name.
/// </summary>
internal static class DocumentMapping
{
    public static BsonMapper Create()
    {
        var mapper = new BsonMapper(typeNameBinder: new LegacyTypeNameBinder())
        {
            ResolveMember = ReadNullTextAsEmpty,
        };
        MapRenamedProperties(mapper);
        return mapper;
    }

    private static void MapRenamedProperties(BsonMapper mapper)
    {
        mapper.Entity<AbilityScore>()
            .Field(score => score.AbilityId, "CharacteristicTypeId")
            .Field(score => score.SavingThrowBonus, "Save");
        mapper.Entity<MonsterSkill>()
            .Field(skill => skill.SkillId, "SkillTypeId")
            .Field(skill => skill.Bonus, "Save");
        mapper.Entity<InitiativeEntry>()
            .Field(entry => entry.IsCurrentTurn, "ItsTurn");
    }

    // Old documents hold nulls where the domain promises text (LiteDB itself stores empty text as null): a non-nullable
    // string property reads null as empty.
    private static void ReadNullTextAsEmpty(Type entityType, MemberInfo member, MemberMapper memberMapper)
    {
        if (memberMapper.DataType != typeof(string) || memberMapper.Setter is null || !IsNonNullable(member))
        {
            return;
        }

        GenericSetter setter = memberMapper.Setter;
        memberMapper.Setter = (target, value) => setter(target, value ?? string.Empty);
    }

    private static bool IsNonNullable(MemberInfo member) =>
        member is PropertyInfo property
        && new NullabilityInfoContext().Create(property).WriteState == NullabilityState.NotNull;
}
