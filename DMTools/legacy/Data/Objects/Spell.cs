using System;

namespace Data.Objects
{
    /// <summary>A spell (imported from 5e.tools). Used to fill spell scrolls in the loot generator.</summary>
    public class Spell
    {
        public Guid Id { get; set; }
        public String Name { get; set; }
        public String Source { get; set; }

        /// <summary>0 for a cantrip.</summary>
        public Int32 Level { get; set; }

        /// <summary>Abjuration, Conjuration, Evocation...</summary>
        public String School { get; set; }

        public Boolean Ritual { get; set; }
        public Boolean Concentration { get; set; }

        public String CastingTime { get; set; }
        public String Range { get; set; }
        public String Components { get; set; }
        public String Duration { get; set; }

        /// <summary>Classes that have the spell on their list, e.g. "Sorcerer, Wizard".</summary>
        public String Classes { get; set; }

        public String Description { get; set; }

        // Methods rather than properties: LiteDB would store getter-only properties.

        /// <summary>"Cantrip", "1st level"...</summary>
        public static String GetLevelText(int level) => level == 0 ? "Cantrip" : Ordinal(level) + " level";

        /// <summary>"Evocation cantrip", "3rd-level evocation (ritual)".</summary>
        public String GetLevelSchoolText()
        {
            string school = School ?? "";
            string text = Level == 0
                ? school + " cantrip"
                : Ordinal(Level) + "-level " + school.ToLowerInvariant();
            return text.Trim() + (Ritual ? " (ritual)" : "");
        }

        public static String Ordinal(int n)
        {
            switch (n)
            {
                case 1: return "1st";
                case 2: return "2nd";
                case 3: return "3rd";
                default: return n + "th";
            }
        }

        public override string ToString() => Name;
    }
}
