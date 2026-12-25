// Not yet brought to the standards (phase 7, file by file): this line goes when it is.
#nullable disable
#pragma warning disable

using System.Reflection;

namespace DMTools.Migrations.FiveETools
{
    /// <summary>The build-only migrations of this assembly, for the database builder.</summary>
    public static class FiveEToolsMigrations
    {
        public static Assembly Assembly => typeof(FiveEToolsMigrations).Assembly;
    }
}
