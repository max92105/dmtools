using System.Collections.Generic;
using System.Linq;
using Domain = DMTools.Domain;
using Legacy = Data.Objects;

namespace DMTools.Helpers
{
    /// <summary>
    /// One-way copies of what a screen shows (legacy objects) as domain entities, for the services of DMTools.Core.
    /// Nothing is copied back: the screens keep saving through their own data code until the Avalonia app replaces them.
    /// </summary>
    public static class LegacyCopies
    {
        public static Domain.Feats.Feat Of(Legacy.Feat feat) => new Domain.Feats.Feat
        {
            Id = feat.Id,
            Name = feat.Name ?? "",
            Source = feat.Source ?? "",
            Prerequisite = feat.Prerequisite ?? "",
            AbilityIncrease = feat.AbilityIncrease ?? "",
            Description = feat.Description ?? "",
        };

        public static Domain.Races.Race Of(Legacy.Race race) => race == null ? null : new Domain.Races.Race
        {
            Id = race.Id,
            Name = race.Name ?? "",
            Description = race.Description ?? "",
            SortOrder = race.SortOrder,
        };

        public static Domain.Races.RaceTrait Of(Legacy.RaceTrait trait) => new Domain.Races.RaceTrait
        {
            Id = trait.Id,
            RaceId = trait.RaceId,
            Name = trait.Name ?? "",
            Cost = trait.Cost,
            Description = trait.Description ?? "",
            SortOrder = trait.SortOrder,
        };

        public static Domain.Classes.CharacterClass Of(Legacy.CharacterClass characterClass) => new Domain.Classes.CharacterClass
        {
            Id = characterClass.Id,
            Name = characterClass.Name ?? "",
            Source = characterClass.Source ?? "",
            HitDie = characterClass.HitDie,
            SubclassTitle = characterClass.SubclassTitle ?? "",
            SavingThrows = characterClass.SavingThrows ?? "",
            ArmorProficiencies = characterClass.ArmorProficiencies ?? "",
            WeaponProficiencies = characterClass.WeaponProficiencies ?? "",
            ToolProficiencies = characterClass.ToolProficiencies ?? "",
            Skills = characterClass.Skills ?? "",
            StartingEquipment = characterClass.StartingEquipment ?? "",
            Multiclassing = characterClass.Multiclassing ?? "",
            SpellcastingAbility = characterClass.SpellcastingAbility ?? "",
            CasterProgression = characterClass.CasterProgression ?? "",
            Description = characterClass.Description ?? "",
            Columns = Of(characterClass.Columns),
            Features = Of(characterClass.Features),
        };

        public static Domain.Classes.Subclass Of(Legacy.Subclass subclass) => new Domain.Classes.Subclass
        {
            Id = subclass.Id,
            ClassId = subclass.ClassId,
            Name = subclass.Name ?? "",
            ShortName = subclass.ShortName ?? "",
            Source = subclass.Source ?? "",
            SpellcastingAbility = subclass.SpellcastingAbility ?? "",
            CasterProgression = subclass.CasterProgression ?? "",
            Description = subclass.Description ?? "",
            Columns = Of(subclass.Columns),
            Features = Of(subclass.Features),
        };

        public static List<Domain.Feats.Feat> Of(IEnumerable<Legacy.Feat> feats) => feats.Select(Of).ToList();

        public static List<Domain.Races.RaceTrait> Of(IEnumerable<Legacy.RaceTrait> traits) => traits.Select(Of).ToList();

        public static List<Domain.Classes.Subclass> Of(IEnumerable<Legacy.Subclass> subclasses) => subclasses.Select(Of).ToList();

        private static List<Domain.Classes.ClassTableColumn> Of(IEnumerable<Legacy.ClassTableColumn> columns)
            => (columns ?? Enumerable.Empty<Legacy.ClassTableColumn>())
                .Select(column => new Domain.Classes.ClassTableColumn
                {
                    Name = column.Name ?? "",
                    Group = column.Group ?? "",
                    Values = (column.Values ?? new List<string>()).Select(value => value ?? "").ToList(),
                })
                .ToList();

        private static List<Domain.Classes.ClassFeature> Of(IEnumerable<Legacy.ClassFeature> features)
            => (features ?? Enumerable.Empty<Legacy.ClassFeature>())
                .Select(feature => new Domain.Classes.ClassFeature
                {
                    Level = feature.Level,
                    Name = feature.Name ?? "",
                    Description = feature.Description ?? "",
                    GainsSubclassFeature = feature.GainsSubclassFeature,
                })
                .ToList();
    }
}
