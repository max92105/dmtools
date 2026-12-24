using DMTools.Core.StatBlocks;
using DMTools.Domain.Monsters;
using DMTools.TestKit;

namespace DMTools.Core.Tests.StatBlocks;

public class StatBlockRendererTests
{
    private static readonly Monster Goblin = new() { Name = "Goblin", Size = "Small", Type = "humanoid", Subtype = "goblinoid", Alignment = "neutral evil", ChallengeRating = 0.25m };

    [Fact]
    public void The_heading_gives_size_type_subtype_and_alignment()
        => Assert.Contains("<h1>Goblin</h1><h2>Small humanoid (goblinoid), neutral evil</h2>", Render(new MonsterStatBlock(Goblin)), StringComparison.Ordinal);

    [Fact]
    public void Text_that_looks_like_HTML_is_shown_as_typed()
    {
        var monster = new Monster { Name = "Fish & <Chips>", Languages = "Can't speak" };

        string html = Render(new MonsterStatBlock(monster));

        Assert.Contains("<h1>Fish &amp; &lt;Chips&gt;</h1>", html, StringComparison.Ordinal);
        Assert.Contains("Can't speak", html, StringComparison.Ordinal);
    }

    [Fact]
    public void A_challenge_rating_reads_the_same_in_every_language()
    {
        using var french = CultureScope.French();

        Assert.Contains("<p>0.25 (proficiency +2)</p>", Render(new MonsterStatBlock(Goblin)), StringComparison.Ordinal);
    }

    [Fact]
    public void By_default_the_page_uses_the_computers_Georgia() =>
        Assert.DoesNotContain("@font-face", Render(new MonsterStatBlock(Goblin)), StringComparison.Ordinal);

    [Fact]
    public void With_embedded_fonts_the_page_gives_Gelasio_as_Georgia_in_its_four_faces()
    {
        string html = StatBlockRenderer.Render(new MonsterStatBlock(Goblin), StatBlockFonts.Embedded);

        string head = html[..html.IndexOf("</head>", StringComparison.Ordinal)];
        Assert.Equal(4, head.Split("@font-face{font-family:'Georgia'").Length - 1);
        Assert.Contains("font-weight:700;font-style:italic;src:url('data:font/ttf;base64,", head, StringComparison.Ordinal);
    }

    [Fact]
    public void The_monsters_own_proficiency_bonus_wins()
    {
        var monster = new Monster { Name = "Veteran", ChallengeRating = 3, ProficiencyBonus = 4 };

        Assert.Contains("<p>3 (proficiency +4)</p>", Render(new MonsterStatBlock(monster)), StringComparison.Ordinal);
    }

    [Fact]
    public void An_attack_without_description_is_written_from_its_fields()
    {
        var monster = new Monster { Name = "Orc", ChallengeRating = 0.5m };
        MonsterStatBlock statBlock = new(monster)
        {
            AbilityScores = [new AbilityScore { MonsterId = monster.Id, AbilityId = Abilities.Strength.Id, Score = 16 }],
            Actions = [new MonsterAction { MonsterId = monster.Id, Name = "Greataxe", Range = "Melee", AttackAbility = "STR", DamageDice = "1d12", DamageBonus = 3, DamageType = "Slashing" }],
        };

        Assert.Contains("<h4>Greataxe. </h4><p>Melee Attack: +5 to hit. Hit: 1d12 + 3 slashing damage.</p>", Render(statBlock), StringComparison.Ordinal);
    }

    [Fact]
    public void Saving_throws_and_skills_follow_the_book_order()
    {
        var monster = new Monster { Name = "Lich" };
        MonsterStatBlock statBlock = new(monster)
        {
            AbilityScores =
            [
                new AbilityScore { MonsterId = monster.Id, AbilityId = Abilities.Wisdom.Id, SavingThrowBonus = 9 },
                new AbilityScore { MonsterId = monster.Id, AbilityId = Abilities.Constitution.Id, SavingThrowBonus = 10 },
            ],
        };

        Assert.Contains("<p>Constitution +10, Wisdom +9</p>", Render(statBlock), StringComparison.Ordinal);
    }

    [Fact]
    public void A_passive_score_is_not_a_distance()
    {
        var monster = new Monster { Name = "Goblin" };
        MonsterStatBlock statBlock = new(monster)
        {
            Senses =
            [
                new MonsterSense { MonsterId = monster.Id, SenseType = SenseTypes.Darkvision, Value = 60 },
                new MonsterSense { MonsterId = monster.Id, SenseType = SenseTypes.PassivePerception, Value = 9 },
            ],
        };

        Assert.Contains("<p>Darkvision 60 ft., Passive Perception 9</p>", Render(statBlock), StringComparison.Ordinal);
    }

    [Fact]
    public void Armor_class_labels_are_shown_when_there_are_several()
    {
        var monster = new Monster { Name = "Mage" };
        MonsterStatBlock statBlock = new(monster)
        {
            ArmorClasses =
            [
                new ArmorClassEntry { MonsterId = monster.Id, Value = 12 },
                new ArmorClassEntry { MonsterId = monster.Id, Label = "with mage armor", Value = 15 },
            ],
        };

        Assert.Contains("<h4>Armor Class </h4><p>12, with mage armor: 15</p>", Render(statBlock), StringComparison.Ordinal);
    }

    [Fact]
    public void Legendary_actions_get_the_monsters_count()
    {
        var monster = new Monster { Name = "Tarrasque", LegendaryActionCount = 5 };
        MonsterStatBlock statBlock = new(monster) { Actions = [new MonsterAction { MonsterId = monster.Id, Name = "Attack", IsLegendary = true, Description = "It attacks." }] };

        Assert.Contains("This creature can take 5 legendary actions,", Render(statBlock), StringComparison.Ordinal);
    }

    [Fact]
    public void Sections_without_content_are_left_out()
    {
        string html = Render(new MonsterStatBlock(Goblin));

        Assert.DoesNotContain("Actions</h3>", html, StringComparison.Ordinal);
        Assert.DoesNotContain("Saving Throws", html, StringComparison.Ordinal);
        Assert.Contains("<h4>Speed </h4><p>\u2014</p>", html, StringComparison.Ordinal);
    }

    private static string Render(MonsterStatBlock statBlock) => StatBlockRenderer.Render(statBlock);
}
