using System;
using System.Collections.Generic;

namespace Data.Objects
{
    /// <summary>A character class (imported from 5e.tools or homebrew). Everything is editable text.</summary>
    public class CharacterClass
    {
        public Guid Id { get; set; }
        public String Name { get; set; }

        /// <summary>"PHB", "XGE"..., or "Homebrew".</summary>
        public String Source { get; set; }

        /// <summary>Faces of the hit die: 6, 8, 10, 12 (0 when the class has none, e.g. sidekicks).</summary>
        public Int32 HitDie { get; set; }

        /// <summary>Name of the subclass choice: "Primal Path", "Arcane Tradition"...</summary>
        public String SubclassTitle { get; set; }

        public String SavingThrows { get; set; }
        public String ArmorProficiencies { get; set; }
        public String WeaponProficiencies { get; set; }
        public String ToolProficiencies { get; set; }
        public String Skills { get; set; }
        public String StartingEquipment { get; set; }
        public String Multiclassing { get; set; }

        /// <summary>"Intelligence"... Empty for a class that doesn't cast spells.</summary>
        public String SpellcastingAbility { get; set; }

        /// <summary>"Full", "1/2", "1/3", "Pact"... Empty for a class that doesn't cast spells.</summary>
        public String CasterProgression { get; set; }

        public String Description { get; set; }

        /// <summary>The class table, levels 1 to 20: Rages, Sneak Attack, Cantrips Known, spell slots (1st...9th)...</summary>
        public List<ClassTableColumn> Columns { get; set; } = new List<ClassTableColumn>();

        public List<ClassFeature> Features { get; set; } = new List<ClassFeature>();

        public override string ToString() => Name;
    }

    /// <summary>A subclass (Path of the Berserker, School of Evocation...).</summary>
    public class Subclass
    {
        public Guid Id { get; set; }
        public Guid ClassId { get; set; }
        public String Name { get; set; }

        /// <summary>"Berserker", "Evocation"...</summary>
        public String ShortName { get; set; }

        public String Source { get; set; }

        /// <summary>For subclasses that grant spellcasting (Eldritch Knight, Arcane Trickster).</summary>
        public String SpellcastingAbility { get; set; }
        public String CasterProgression { get; set; }

        public String Description { get; set; }

        /// <summary>Extra class table columns (e.g. the Eldritch Knight's Cantrips Known / spell slots).</summary>
        public List<ClassTableColumn> Columns { get; set; } = new List<ClassTableColumn>();

        public List<ClassFeature> Features { get; set; } = new List<ClassFeature>();

        public override string ToString() => Name;
    }

    /// <summary>One column of a class table: a value for each level, 1 to 20.</summary>
    public class ClassTableColumn
    {
        public const string SpellSlotsGroup = "Spell Slots per Spell Level";
        public const int Levels = 20;

        /// <summary>"Rages", "Sneak Attack", "1st" (a spell slot level)...</summary>
        public String Name { get; set; }

        /// <summary>Columns shown under a common header, e.g. <see cref="SpellSlotsGroup"/>. Empty for most.</summary>
        public String Group { get; set; }

        /// <summary>20 values, index 0 = level 1. "2", "+2", "1d6", "Unlimited", "—"...</summary>
        public List<String> Values { get; set; } = new List<String>();
    }

    /// <summary>A class or subclass feature gained at a level.</summary>
    public class ClassFeature
    {
        public Int32 Level { get; set; }
        public String Name { get; set; }
        public String Description { get; set; }

        /// <summary>Class feature that is the subclass choice / a level where the subclass grants features.</summary>
        public Boolean GainsSubclassFeature { get; set; }
    }
}
