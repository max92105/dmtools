using DMTools.Domain.Monsters;
using DMTools.Domain.Rules;
using DMTools.Presentation.Editing;

namespace DMTools.Presentation.Monsters.Editor;

// Loading a stat block into the fields, and building the stat block back from them.
public sealed partial class MonsterEditorViewModel
{
    private Monster _loadedMonster = new();

    private Guid MonsterId => _loadedMonster.Id;

    /// <summary>The stat block as edited now: a copy of the one loaded, with the editor's fields.</summary>
    public MonsterStatBlock Build()
    {
        Monster monster = Copies.Of(_loadedMonster);
        WriteFields(monster);
        Guid id = monster.Id;
        return new MonsterStatBlock(monster)
        {
            AbilityScores = [.. AbilityScores.Select(row => row.ToPart(id, 0))],
            Skills = [.. Skills.Where(row => row.IsKept).Select(row => row.ToPart(id, 0))],
            ArmorClasses = [.. ArmorClasses.Rows.Select((row, index) => row.ToPart(id, index))],
            Speeds = [.. Speeds.Rows.Select((row, index) => row.ToPart(id, index))],
            Senses = [.. Senses.Rows.Select((row, index) => row.ToPart(id, index))],
            DamageModifiers = [.. DamageModifiers.Rows.Select((row, index) => row.ToPart(id, index))],
            Traits = [.. Traits.Rows.Select((row, index) => row.ToPart(id, index))],
            Actions = [.. Actions.Rows.Select((row, index) => row.ToPart(id, index))],
        };
    }

    private static MonsterStatBlock NewMonster()
    {
        var monster = new Monster { Size = "Medium", Type = "Humanoid", Alignment = "Unaligned", HitPoints = 10 };
        return new MonsterStatBlock(monster)
        {
            ArmorClasses = [new ArmorClassEntry { MonsterId = monster.Id, Value = ArmorClassRow.UsualValue }],
            Speeds = [new MonsterSpeed { MonsterId = monster.Id, SpeedType = SpeedTypes.Walk, Value = SpeedRow.UsualFeet }],
        };
    }

    /// <param name="statBlock">What to edit.</param>
    /// <param name="isUnsaved">Not saved yet: it is "changed" from the start, so it can be saved as it is.</param>
    private void Load(MonsterStatBlock statBlock, bool isUnsaved)
    {
        _loading = true;
        try
        {
            _loadedMonster = statBlock.Monster;
            ReadFields(statBlock.Monster);
            LoadChoices(statBlock.Monster);
            LoadAbilitiesAndSkills(statBlock);
            ArmorClasses.Load(statBlock.ArmorClasses.OrderBy(part => part.SortOrder).Select(part => new ArmorClassRow(part)));
            Speeds.Load(statBlock.Speeds.OrderBy(part => part.SortOrder).Select(part => new SpeedRow(part)));
            Senses.Load(statBlock.Senses.OrderBy(part => part.SortOrder).Select(part => new SenseRow(part)));
            DamageModifiers.Load(statBlock.DamageModifiers.OrderBy(part => part.SortOrder).Select(part => new DamageModifierRow(part)));
            Traits.Load(statBlock.Traits.OrderBy(part => part.SortOrder).Select(part => new TraitRow(part)));
            Actions.Load(statBlock.Actions.OrderBy(part => part.SortOrder).Select(part => new ActionRow(part, AttackBonusFor)));
            IsNew = isUnsaved;
        }
        finally
        {
            _loading = false;
        }

        _savedText = isUnsaved ? "" : Copies.TextOf(Build());
        RefreshState();
        DrawPreview();
    }

    private void ReadFields(Monster monster)
    {
        Name = monster.Name;
        Size = monster.Size;
        Type = monster.Type;
        Subtype = monster.Subtype;
        Alignment = monster.Alignment;
        HitPoints = monster.HitPoints;
        HitDice = monster.HitDice;
        ChallengeRating = new ChallengeRatingChoice(monster.ChallengeRating);
        ProficiencyBonus = monster.ProficiencyBonus;
        Languages = monster.Languages;
        ConditionImmunities = monster.ConditionImmunities;
        LegendaryActionCount = monster.LegendaryActionCount;
        LairActionsIntro = monster.LairActionsIntro;
        RegionalEffects = monster.RegionalEffects;
    }

    private void WriteFields(Monster monster)
    {
        monster.Name = Name.Trim();
        monster.Size = Size.Trim();
        monster.Type = Type.Trim();
        monster.Subtype = Subtype.Trim();
        monster.Alignment = Alignment.Trim();
        monster.HitPoints = HitPoints;
        monster.HitDice = HitDice.Trim();
        monster.ChallengeRating = ChallengeRating?.Value ?? 0m;
        monster.ProficiencyBonus = ProficiencyBonus;
        monster.Languages = Languages.Trim();
        monster.ConditionImmunities = ConditionImmunities.Trim();
        monster.LegendaryActionCount = LegendaryActionCount;
        monster.LairActionsIntro = LairActionsIntro.Trim();
        monster.RegionalEffects = RegionalEffects.Trim();
        monster.ArmorClass = ArmorClasses.Rows.FirstOrDefault()?.Value ?? monster.ArmorClass;

        // The lists above replace the old text fields of monsters made before them; left there, an archive import
        // would bring the old values back (OldMonsterStatistics fills an empty list from its text).
        monster.Speed = "";
        monster.Senses = "";
        monster.DamageVulnerabilities = "";
        monster.DamageResistances = "";
        monster.DamageImmunities = "";
    }

    /// <summary>One score per ability (a missing one at 10; of two, the first), and a row for each of the 18 skills.</summary>
    private void LoadAbilitiesAndSkills(MonsterStatBlock statBlock)
    {
        foreach (AbilityScoreRow row in AbilityScores)
        {
            row.PropertyChanged -= OnRowEdited;
        }

        foreach (SkillRow row in Skills)
        {
            row.PropertyChanged -= OnRowEdited;
        }

        AbilityScores = [.. Abilities.All.Select(ability => new AbilityScoreRow(
            statBlock.AbilityScores.FirstOrDefault(score => score.AbilityId == ability.Id) ?? new AbilityScore { AbilityId = ability.Id },
            ability,
            ProficiencyBonusNow))];
        Skills = [.. Domain.Monsters.Skills.All.Select(skill => new SkillRow(
            statBlock.Skills.FirstOrDefault(found => found.SkillId == skill.Id),
            skill,
            ScoreOf,
            ProficiencyBonusNow))];

        foreach (AbilityScoreRow row in AbilityScores)
        {
            row.PropertyChanged += OnRowEdited;
        }

        foreach (SkillRow row in Skills)
        {
            row.PropertyChanged += OnRowEdited;
        }
    }

    private void OnRowEdited(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        if (!_loading)
        {
            OnEdited();
        }
    }

    private int ProficiencyBonusNow() =>
        ProficiencyBonus > 0 ? ProficiencyBonus : Domain.Rules.ProficiencyBonus.ForChallengeRating(ChallengeRating?.Value ?? 0m);

    private int ScoreOf(Ability ability) =>
        AbilityScores.FirstOrDefault(row => row.Ability == ability)?.Score ?? AbilityModifier.AverageScore;

    /// <summary>The attack bonus of an action using an ability ("STR"); null for no ability.</summary>
    private int? AttackBonusFor(string abbreviation) =>
        Abilities.All.FirstOrDefault(ability => ability.Abbreviation == abbreviation) is { } ability
            ? MonsterBonuses.Proficient(ScoreOf(ability), ProficiencyBonusNow())
            : null;
}
