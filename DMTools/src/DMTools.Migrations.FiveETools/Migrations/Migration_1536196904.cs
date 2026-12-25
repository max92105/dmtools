// Not yet brought to the standards (phase 7, file by file): this line goes when it is.
#nullable disable
#pragma warning disable

using DMTools.Migrations.FiveETools.Mapping;
using DMTools.Domain;
using DMTools.Domain.Classes;
using DMTools.Domain.Feats;
using DMTools.Domain.HouseRules;
using DMTools.Domain.Loot;
using DMTools.Domain.Monsters;
using DMTools.Domain.Races;
using DMTools.Domain.Rules;
using DMTools.Domain.Spells;
using DMTools.Migrations;
using DMTools.Persistence.Documents;
using Microsoft.Extensions.Logging;
using LiteDB;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.IO;

namespace DMTools.Migrations.FiveETools.Migrations
{
    public class Migration_1536196904 : Migration
    {
        public override long Version => 1536196904;
        public override string Description => "Initial import of SRD monsters, characteristics, skills, special abilities and actions";

        public override void Up(ILiteDatabase db, ILogger logger)
        {
            var monstersCollection = db.GetCollection<Monster>("monsters");
            var characteristicsCollection = db.GetCollection<AbilityScore>("characteristics");
            var characteristicTypesCollection = db.GetCollection<LookupEntry>("characteristicTypes");
            var skillsCollection = db.GetCollection<MonsterSkill>("skills");
            var skillTypesCollection = db.GetCollection<LookupEntry>("skillTypes");
            var specialAbilitiesCollection = db.GetCollection<MonsterTrait>("specialAbilities");
            var actionsCollection = db.GetCollection<MonsterAction>("actions");

            // Upsert CharacteristicTypes (fixed GUIDs — safe to re-run)
            InsertCharacteristicType(characteristicTypesCollection, Abilities.Strength.Id, "Strength");
            InsertCharacteristicType(characteristicTypesCollection, Abilities.Dexterity.Id, "Dexterity");
            InsertCharacteristicType(characteristicTypesCollection, Abilities.Constitution.Id, "Constitution");
            InsertCharacteristicType(characteristicTypesCollection, Abilities.Intelligence.Id, "Intelligence");
            InsertCharacteristicType(characteristicTypesCollection, Abilities.Wisdom.Id, "Wisdom");
            InsertCharacteristicType(characteristicTypesCollection, Abilities.Charisma.Id, "Charisma");

            // Upsert SkillTypes (fixed GUIDs — safe to re-run)
            InsertSkillType(skillTypesCollection, Skills.Acrobatics.Id, "Acrobatics");
            InsertSkillType(skillTypesCollection, Skills.AnimalHandling.Id, "AnimalHandling");
            InsertSkillType(skillTypesCollection, Skills.Arcana.Id, "Arcana");
            InsertSkillType(skillTypesCollection, Skills.Athletics.Id, "Athletics");
            InsertSkillType(skillTypesCollection, Skills.Deception.Id, "Deception");
            InsertSkillType(skillTypesCollection, Skills.History.Id, "History");
            InsertSkillType(skillTypesCollection, Skills.Insight.Id, "Insight");
            InsertSkillType(skillTypesCollection, Skills.Intimidation.Id, "Intimidation");
            InsertSkillType(skillTypesCollection, Skills.Investigation.Id, "Investigation");
            InsertSkillType(skillTypesCollection, Skills.Medicine.Id, "Medicine");
            InsertSkillType(skillTypesCollection, Skills.Nature.Id, "Nature");
            InsertSkillType(skillTypesCollection, Skills.Perception.Id, "Perception");
            InsertSkillType(skillTypesCollection, Skills.Performance.Id, "Performance");
            InsertSkillType(skillTypesCollection, Skills.Persuasion.Id, "Persuasion");
            InsertSkillType(skillTypesCollection, Skills.Religion.Id, "Religion");
            InsertSkillType(skillTypesCollection, Skills.SleightOfHand.Id, "SleightOfHand");
            InsertSkillType(skillTypesCollection, Skills.Stealth.Id, "Stealth");
            InsertSkillType(skillTypesCollection, Skills.Survival.Id, "Survival");

            // Skip monster JSON import if monsters already exist in the database
            if (monstersCollection.Count() > 0)
            {
                Console.WriteLine("  Monsters already present — skipping JSON import.");
                monstersCollection.EnsureIndex(m => m.Name);
                characteristicsCollection.EnsureIndex(c => c.MonsterId);
                skillsCollection.EnsureIndex(s => s.MonsterId);
                specialAbilitiesCollection.EnsureIndex(sa => sa.MonsterId);
                actionsCollection.EnsureIndex(a => a.MonsterId);
                return;
            }

            // Import monsters from JSON
            using (StreamReader streamReader = new StreamReader(Path.Combine(AppContext.BaseDirectory, "5e-SRD-Monsters.json")))
            {
                string json = streamReader.ReadToEnd();
                List<MonsterJsonImport> monsters = JsonConvert.DeserializeObject<List<MonsterJsonImport>>(json);

                foreach (MonsterJsonImport monsterImport in monsters)
                {
                    Guid monsterId = Guid.NewGuid();

                    var monster = new Monster
                    {
                        Id = monsterId,
                        Name = monsterImport.name,
                        Size = monsterImport.size,
                        Type = monsterImport.type,
                        Subtype = monsterImport.subtype,
                        Alignment = monsterImport.alignment,
                        ArmorClass = monsterImport.armor_class,
                        HitPoints = monsterImport.hit_points,
                        HitDice = monsterImport.hit_dice,
                        Speed = monsterImport.speed,
                        DamageVulnerabilities = monsterImport.damage_vulnerabilities,
                        DamageResistances = monsterImport.damage_resistances,
                        DamageImmunities = monsterImport.damage_immunities,
                        ConditionImmunities = monsterImport.condition_immunities,
                        Senses = monsterImport.senses,
                        Languages = monsterImport.languages,
                        ChallengeRating = monsterImport.challenge_rating
                    };
                    monstersCollection.Insert(monster);

                    // Characteristics
                    InsertCharacteristic(characteristicsCollection, monsterId, Abilities.Strength.Id, monsterImport.strength, monsterImport.strength_save);
                    InsertCharacteristic(characteristicsCollection, monsterId, Abilities.Dexterity.Id, monsterImport.dexterity, monsterImport.dexterity_save);
                    InsertCharacteristic(characteristicsCollection, monsterId, Abilities.Constitution.Id, monsterImport.constitution, monsterImport.constitution_save);
                    InsertCharacteristic(characteristicsCollection, monsterId, Abilities.Intelligence.Id, monsterImport.intelligence, monsterImport.intelligence_save);
                    InsertCharacteristic(characteristicsCollection, monsterId, Abilities.Wisdom.Id, monsterImport.wisdom, monsterImport.wisdom_save);
                    InsertCharacteristic(characteristicsCollection, monsterId, Abilities.Charisma.Id, monsterImport.charisma, monsterImport.charisma_save);

                    // Skills
                    if (monsterImport.acrobatics != 0)
                        InsertSkill(skillsCollection, monsterId, Skills.Acrobatics.Id, monsterImport.acrobatics);
                    if (monsterImport.arcana != 0)
                        InsertSkill(skillsCollection, monsterId, Skills.Arcana.Id, monsterImport.arcana);
                    if (monsterImport.athletics != 0)
                        InsertSkill(skillsCollection, monsterId, Skills.Athletics.Id, monsterImport.athletics);
                    if (monsterImport.deception != 0)
                        InsertSkill(skillsCollection, monsterId, Skills.Deception.Id, monsterImport.deception);
                    if (monsterImport.history != 0)
                        InsertSkill(skillsCollection, monsterId, Skills.History.Id, monsterImport.history);
                    if (monsterImport.insight != 0)
                        InsertSkill(skillsCollection, monsterId, Skills.Insight.Id, monsterImport.insight);
                    if (monsterImport.intimidation != 0)
                        InsertSkill(skillsCollection, monsterId, Skills.Intimidation.Id, monsterImport.intimidation);
                    if (monsterImport.investigation != 0)
                        InsertSkill(skillsCollection, monsterId, Skills.Investigation.Id, monsterImport.investigation);
                    if (monsterImport.medicine != 0)
                        InsertSkill(skillsCollection, monsterId, Skills.Medicine.Id, monsterImport.medicine);
                    if (monsterImport.nature != 0)
                        InsertSkill(skillsCollection, monsterId, Skills.Nature.Id, monsterImport.nature);
                    if (monsterImport.perception != 0)
                        InsertSkill(skillsCollection, monsterId, Skills.Perception.Id, monsterImport.perception);
                    if (monsterImport.performance != 0)
                        InsertSkill(skillsCollection, monsterId, Skills.Performance.Id, monsterImport.performance);
                    if (monsterImport.persuasion != 0)
                        InsertSkill(skillsCollection, monsterId, Skills.Persuasion.Id, monsterImport.persuasion);
                    if (monsterImport.religion != 0)
                        InsertSkill(skillsCollection, monsterId, Skills.Religion.Id, monsterImport.religion);
                    if (monsterImport.stealth != 0)
                        InsertSkill(skillsCollection, monsterId, Skills.Stealth.Id, monsterImport.stealth);
                    if (monsterImport.survival != 0)
                        InsertSkill(skillsCollection, monsterId, Skills.Survival.Id, monsterImport.survival);

                    // Special Abilities
                    if (monsterImport.special_abilities != null)
                    {
                        foreach (SpecialAbilityImport sa in monsterImport.special_abilities)
                        {
                            var specialAbility = new MonsterTrait
                            {
                                Id = Guid.NewGuid(),
                                MonsterId = monsterId,
                                Name = sa.name,
                                Description = sa.desc,
                                AttackBonus = sa.attack_bonus
                            };
                            specialAbilitiesCollection.Insert(specialAbility);
                        }
                    }

                    // Actions
                    if (monsterImport.actions != null)
                    {
                        foreach (ActionImport action in monsterImport.actions)
                        {
                            var newAction = new MonsterAction
                            {
                                Id = Guid.NewGuid(),
                                MonsterId = monsterId,
                                Name = action.name,
                                Description = action.desc,
                                AttackBonus = action.attack_bonus,
                                DamageDice = action.damage_dice,
                                DamageBonus = action.damage_bonus,
                                IsLegendary = false
                            };
                            actionsCollection.Insert(newAction);
                        }
                    }

                    // Legendary Actions
                    if (monsterImport.legendary_actions != null)
                    {
                        foreach (LegendaryAction legendaryAction in monsterImport.legendary_actions)
                        {
                            var newAction = new MonsterAction
                            {
                                Id = Guid.NewGuid(),
                                MonsterId = monsterId,
                                Name = legendaryAction.name,
                                Description = legendaryAction.desc,
                                AttackBonus = legendaryAction.attack_bonus,
                                IsLegendary = true
                            };
                            actionsCollection.Insert(newAction);
                        }
                    }
                }
            }

            // Create indexes
            monstersCollection.EnsureIndex(m => m.Name);
            characteristicsCollection.EnsureIndex(c => c.MonsterId);
            skillsCollection.EnsureIndex(s => s.MonsterId);
            specialAbilitiesCollection.EnsureIndex(sa => sa.MonsterId);
            actionsCollection.EnsureIndex(a => a.MonsterId);
        }


        private void InsertCharacteristicType(ILiteCollection<LookupEntry> collection, Guid id, string name)
        {
            collection.Upsert(new LookupEntry { Id = id, Name = name });
        }

        private void InsertSkillType(ILiteCollection<LookupEntry> collection, Guid id, string name)
        {
            collection.Upsert(new LookupEntry { Id = id, Name = name });
        }

        private void InsertCharacteristic(ILiteCollection<AbilityScore> collection, Guid monsterId, Guid characteristicTypeId, short score, short save)
        {
            var c = new AbilityScore
            {
                Id = Guid.NewGuid(),
                MonsterId = monsterId,
                AbilityId = characteristicTypeId,
                Score = score,
                SavingThrowBonus = save
            };
            collection.Insert(c);
        }

        private void InsertSkill(ILiteCollection<MonsterSkill> collection, Guid monsterId, Guid skillTypeId, short save)
        {
            var s = new MonsterSkill
            {
                Id = Guid.NewGuid(),
                MonsterId = monsterId,
                SkillId = skillTypeId,
                Bonus = save
            };
            collection.Insert(s);
        }
    }
}
