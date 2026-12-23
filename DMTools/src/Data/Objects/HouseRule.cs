using System;

namespace Data.Objects
{
    /// <summary>
    /// A house rule: a titled text shown on the House Rules page. In the text, a line starting with "## " is a
    /// sub-heading, and consecutive lines with " | " form a table (the first line is its header).
    /// </summary>
    public class HouseRule
    {
        public Guid Id { get; set; }
        public String Title { get; set; }
        public String Content { get; set; }

        /// <summary>Position in the list (0 first).</summary>
        public Int32 SortOrder { get; set; }

        public override string ToString() => Title;
    }
}
