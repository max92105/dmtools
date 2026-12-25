using DMTools.Domain;
using DMTools.Domain.Monsters;
using DMTools.Migrations.FiveETools.Mapping;
using DMTools.Persistence.Documents;
using LiteDB;
using Microsoft.Extensions.Logging;
using Newtonsoft.Json;

namespace DMTools.Migrations.FiveETools.Migrations;

/// <summary>
/// The first import: the ability and skill names, then the SRD monsters of 5e-SRD-Monsters.json with their ability
/// scores, skills, special abilities and actions. The monsters are skipped when the database already has some.
/// </summary>
public sealed partial class ImportSrdMonsters : Migration
{
    /// <summary>The skill names as the first import wrote them, without spaces ("AnimalHandling", "SleightOfHand").</summary>
    private static readonly (Skill Skill, string Name)[] StoredSkillNames =
    [
        (Skills.Acrobatics, "Acrobatics"),
        (Skills.AnimalHandling, "AnimalHandling"),
        (Skills.Arcana, "Arcana"),
        (Skills.Athletics, "Athletics"),
        (Skills.Deception, "Deception"),
        (Skills.History, "History"),
        (Skills.Insight, "Insight"),
        (Skills.Intimidation, "Intimidation"),
        (Skills.Investigation, "Investigation"),
        (Skills.Medicine, "Medicine"),
        (Skills.Nature, "Nature"),
        (Skills.Perception, "Perception"),
        (Skills.Performance, "Performance"),
        (Skills.Persuasion, "Persuasion"),
        (Skills.Religion, "Religion"),
        (Skills.SleightOfHand, "SleightOfHand"),
        (Skills.Stealth, "Stealth"),
        (Skills.Survival, "Survival"),
    ];

    public override long Version => 1536196904;

    public override string Description => "Initial import of SRD monsters, characteristics, skills, special abilities and actions";

    public override void Up(ILiteDatabase database, ILogger logger)
    {
        ArgumentNullException.ThrowIfNull(database);
        WriteAbilityAndSkillNames(database);
        if (database.Monsters().Count() > 0)
        {
            LogMonstersSkipped(logger);
        }
        else
        {
            List<SrdMonster> monsters = JsonConvert.DeserializeObject<List<SrdMonster>>(
                File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "5e-SRD-Monsters.json"))) ?? [];
            monsters.ForEach(monster => Import(database, monster));
        }

        EnsureIndexes(database);
    }

    /// <summary>The lookup names, with the ids the database has always used (written again on each run).</summary>
    private static void WriteAbilityAndSkillNames(ILiteDatabase database)
    {
        database.AbilityNames().Upsert(Abilities.All.Select(ability => new LookupEntry { Id = ability.Id, Name = ability.Name }));

        database.SkillNames().Upsert(StoredSkillNames.Select(skill => new LookupEntry { Id = skill.Skill.Id, Name = skill.Name }));
    }

    private static void Import(ILiteDatabase database, SrdMonster srdMonster)
    {
        Guid monsterId = Guid.NewGuid();
        database.Monsters().Insert(ToMonster(srdMonster, monsterId));
        database.AbilityScores().Insert(srdMonster.AbilityScores().Select(score => new AbilityScore
        {
            Id = Guid.NewGuid(),
            MonsterId = monsterId,
            AbilityId = score.Ability.Id,
            Score = score.Score,
            SavingThrowBonus = score.SavingThrowBonus,
        }));
        database.MonsterSkills().Insert(srdMonster.SkillBonuses().Select(skill => new MonsterSkill
        {
            Id = Guid.NewGuid(),
            MonsterId = monsterId,
            SkillId = skill.Skill.Id,
            Bonus = skill.Bonus,
        }));
        database.MonsterTraits().Insert((srdMonster.SpecialAbilities ?? []).Select(trait => new MonsterTrait
        {
            Id = Guid.NewGuid(),
            MonsterId = monsterId,
            Name = AsInFile(trait.Name),
            Description = AsInFile(trait.Description),
            AttackBonus = trait.AttackBonus,
        }));
        database.MonsterActions().Insert([.. (srdMonster.Actions ?? []).Select(action => ToAction(action, monsterId)),
            .. (srdMonster.LegendaryActions ?? []).Select(action => ToLegendaryAction(action, monsterId))]);
    }

    private static Monster ToMonster(SrdMonster srdMonster, Guid monsterId) => new()
    {
        Id = monsterId,
        Name = AsInFile(srdMonster.Name),
        Size = AsInFile(srdMonster.Size),
        Type = AsInFile(srdMonster.Type),
        Subtype = AsInFile(srdMonster.Subtype),
        Alignment = AsInFile(srdMonster.Alignment),
        ArmorClass = srdMonster.ArmorClass,
        HitPoints = srdMonster.HitPoints,
        HitDice = AsInFile(srdMonster.HitDice),
        Speed = AsInFile(srdMonster.Speed),
        DamageVulnerabilities = AsInFile(srdMonster.DamageVulnerabilities),
        DamageResistances = AsInFile(srdMonster.DamageResistances),
        DamageImmunities = AsInFile(srdMonster.DamageImmunities),
        ConditionImmunities = AsInFile(srdMonster.ConditionImmunities),
        Senses = AsInFile(srdMonster.Senses),
        Languages = AsInFile(srdMonster.Languages),
        ChallengeRating = srdMonster.ChallengeRating,
    };

    private static MonsterAction ToAction(SrdMonsterAction action, Guid monsterId) => new()
    {
        Id = Guid.NewGuid(),
        MonsterId = monsterId,
        Name = AsInFile(action.Name),
        Description = AsInFile(action.Description),
        AttackBonus = action.AttackBonus,
        DamageDice = AsInFile(action.DamageDice),
        DamageBonus = action.DamageBonus,
    };

    private static MonsterAction ToLegendaryAction(SrdMonsterTrait action, Guid monsterId) => new()
    {
        Id = Guid.NewGuid(),
        MonsterId = monsterId,
        Name = AsInFile(action.Name),
        Description = AsInFile(action.Description),
        AttackBonus = action.AttackBonus,
        IsLegendary = true,
    };

    /// <summary>A text the file leaves out stays out of the document (null): the shipped database was built that way.</summary>
    private static string AsInFile(string? text) => text!;

    private static void EnsureIndexes(ILiteDatabase database)
    {
        database.Monsters().EnsureIndex(monster => monster.Name);
        database.AbilityScores().EnsureIndex(score => score.MonsterId);
        database.MonsterSkills().EnsureIndex(skill => skill.MonsterId);
        database.MonsterTraits().EnsureIndex(trait => trait.MonsterId);
        database.MonsterActions().EnsureIndex(action => action.MonsterId);
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Monsters already present: the SRD monsters are not imported")]
    private static partial void LogMonstersSkipped(ILogger logger);
}
