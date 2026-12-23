namespace DMTools.Domain.Monsters;

/// <summary>The 18 skills, with the ids the database has always used for them and the ability each one uses.</summary>
public static class Skills
{
    public static readonly Skill Acrobatics = new(new Guid("9573927d-9c94-421d-8b18-b2debeef8745"), "Acrobatics", Abilities.Dexterity);
    public static readonly Skill AnimalHandling = new(new Guid("886c05c7-3d9c-45b0-87ca-216b71d909bc"), "Animal Handling", Abilities.Wisdom);
    public static readonly Skill Arcana = new(new Guid("8ae70126-bc8d-47d7-b3a6-86e29790b1fd"), "Arcana", Abilities.Intelligence);
    public static readonly Skill Athletics = new(new Guid("cf72463a-79f8-450d-8813-4a16c8b9c958"), "Athletics", Abilities.Strength);
    public static readonly Skill Deception = new(new Guid("69ce9255-0b61-4628-9054-e5179740b346"), "Deception", Abilities.Charisma);
    public static readonly Skill History = new(new Guid("8187ded7-d483-4be3-9325-377e0c642cbd"), "History", Abilities.Intelligence);
    public static readonly Skill Insight = new(new Guid("7bb93d48-b4ec-4af5-b75d-433bffc170ae"), "Insight", Abilities.Wisdom);
    public static readonly Skill Intimidation = new(new Guid("cf572e73-3539-453a-9993-7c99f117ae0a"), "Intimidation", Abilities.Charisma);
    public static readonly Skill Investigation = new(new Guid("29ce9bab-55f7-434b-8566-8a1dfd6e534f"), "Investigation", Abilities.Intelligence);
    public static readonly Skill Medicine = new(new Guid("713e2b39-358b-4984-b668-fa1359ff9baf"), "Medicine", Abilities.Wisdom);
    public static readonly Skill Nature = new(new Guid("f2a4a614-9d7f-4f97-8fa2-7a7fbaa136b5"), "Nature", Abilities.Intelligence);
    public static readonly Skill Perception = new(new Guid("567426db-519a-410b-86c1-7a46293fed4c"), "Perception", Abilities.Wisdom);
    public static readonly Skill Performance = new(new Guid("887ee217-163d-4938-a1d8-f6e767d609c5"), "Performance", Abilities.Charisma);
    public static readonly Skill Persuasion = new(new Guid("47d5d78b-ff2a-48c2-ba55-53ed459f1c1e"), "Persuasion", Abilities.Charisma);
    public static readonly Skill Religion = new(new Guid("f9de3362-b90e-411e-8c4e-0b789ba879b8"), "Religion", Abilities.Intelligence);
    public static readonly Skill SleightOfHand = new(new Guid("2fa5771b-7a73-46db-91b1-9a9f1fb362c4"), "Sleight of Hand", Abilities.Dexterity);
    public static readonly Skill Stealth = new(new Guid("c3b1adb9-73db-40a5-9b7e-6b3bb93b46d6"), "Stealth", Abilities.Dexterity);
    public static readonly Skill Survival = new(new Guid("18b8f0cf-00ee-47ac-b207-b99fbed6dc31"), "Survival", Abilities.Wisdom);

    /// <summary>In alphabetical order, as the books list them.</summary>
    public static readonly IReadOnlyList<Skill> All =
    [
        Acrobatics, AnimalHandling, Arcana, Athletics, Deception, History, Insight, Intimidation, Investigation,
        Medicine, Nature, Perception, Performance, Persuasion, Religion, SleightOfHand, Stealth, Survival,
    ];
}
