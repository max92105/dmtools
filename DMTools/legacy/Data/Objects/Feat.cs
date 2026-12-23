using System;

namespace Data.Objects
{
    /// <summary>A feat (imported from 5e.tools or homebrew).</summary>
    public class Feat
    {
        public Guid Id { get; set; }
        public String Name { get; set; }

        /// <summary>Book the feat comes from ("PHB", "XGE"...), or "Homebrew".</summary>
        public String Source { get; set; }

        /// <summary>e.g. "Dexterity 13 or higher", "Elf or Half-Elf". Empty when there is none.</summary>
        public String Prerequisite { get; set; }

        /// <summary>e.g. "+1 Constitution", "+1 to Strength or Dexterity". Empty when there is none.</summary>
        public String AbilityIncrease { get; set; }

        public String Description { get; set; }
    }
}
