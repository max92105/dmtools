using System;
using System.Collections.Generic;

namespace Data.Objects
{
    /// <summary>
    /// A Dungeon Master's Guide treasure table, by challenge rating: "Individual" treasure (coins carried by one
    /// creature) or "Hoard" (coins + a d100 roll for gems / art objects / magic items).
    /// </summary>
    public class TreasureTable
    {
        public const string IndividualKind = "Individual";
        public const string HoardKind = "Hoard";

        public Guid Id { get; set; }

        /// <summary><see cref="IndividualKind"/> or <see cref="HoardKind"/>.</summary>
        public String Kind { get; set; }

        /// <summary>"Challenge 0-4"...</summary>
        public String Name { get; set; }

        public Int32 MinCr { get; set; }
        public Int32 MaxCr { get; set; }

        /// <summary>Hoard only: coins always found, by denomination ("gp" → "2d6*10").</summary>
        public Dictionary<String, String> Coins { get; set; } = new Dictionary<String, String>();

        /// <summary>d100 rows.</summary>
        public List<TreasureRow> Rows { get; set; } = new List<TreasureRow>();

        public override string ToString() => Name;
    }

    /// <summary>One d100 range of a treasure table.</summary>
    public class TreasureRow
    {
        public Int32 Min { get; set; }
        public Int32 Max { get; set; }

        /// <summary>Coins by denomination ("cp" → "4d6*100").</summary>
        public Dictionary<String, String> Coins { get; set; } = new Dictionary<String, String>();

        /// <summary>Gemstones: Type is the value in gp ("50"), Amount the dice ("2d6"). Null when none.</summary>
        public TreasureRoll Gems { get; set; }

        /// <summary>Art objects: Type is the value in gp ("250"). Null when none.</summary>
        public TreasureRoll ArtObjects { get; set; }

        /// <summary>Rolls on the magic item tables: Type is the table letter ("A"..."I").</summary>
        public List<TreasureRoll> MagicItems { get; set; } = new List<TreasureRoll>();
    }

    public class TreasureRoll
    {
        public String Type { get; set; }
        public String Amount { get; set; }
    }
}
