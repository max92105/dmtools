using System;

namespace Data.Objects
{
    /// <summary>A race tag (Elf, Dwarf...) of the Race Points system: it unlocks its race-specific traits.</summary>
    public class Race
    {
        public Guid Id { get; set; }
        public String Name { get; set; }
        public String Description { get; set; }
        public Int32 SortOrder { get; set; }

        public override string ToString() => Name;
    }

    /// <summary>A trait bought with Race Points: a common trait (RaceId empty) or one locked to a race.</summary>
    public class RaceTrait
    {
        public Guid Id { get; set; }

        /// <summary>The race it belongs to, or Guid.Empty for a common trait (available to all).</summary>
        public Guid RaceId { get; set; }

        public String Name { get; set; }

        /// <summary>Race Points cost; negative for a drawback that gives points back.</summary>
        public Int32 Cost { get; set; }

        public String Description { get; set; }
        public Int32 SortOrder { get; set; }

        public override string ToString() => Name;
    }
}
