using System;
using System.Configuration;
using System.IO;

namespace Data.Constants
{
    /// <summary>
    /// Where the database is.
    /// <list type="bullet">
    /// <item>DM Tools: each Windows user has their own database, %LocalAppData%\DMTools\DmToolDatabase.db, which
    /// DMTools.Helpers.DatabaseSetup creates on first launch from the database shipped with the app
    /// (<see cref="ShippedDatabasePath"/>), then keeps up to date with the new migrations.</item>
    /// <item>DatabaseCreationTool: the "DatabasePath" setting of its App.config points at the shipped database
    /// (DMTools\Database\DmToolDatabase.db in the solution), which it builds.</item>
    /// </list>
    /// A "DatabasePath" setting may be absolute, relative to the program's folder, or contain %VARIABLES%; empty means the
    /// user's database.
    /// </summary>
    public sealed class DatabaseInfo
    {
        public const string FileName = "DmToolDatabase.db";

        /// <summary>Where DM Tools 1.1 and earlier kept the database (writing there needs administrator rights).</summary>
        public static readonly string LegacyDatabasePath = Path.Combine(@"C:\Program Files\DMTools", FileName);

        /// <summary>The current Windows user's database.</summary>
        public static readonly string UserDatabasePath =
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "DMTools", FileName);

        /// <summary>The database installed with DM Tools, next to the program (Database\DmToolDatabase.db): read only.</summary>
        public static readonly string ShippedDatabasePath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Database", FileName);

        public static String DatabasePath = Resolve(ConfigurationManager.AppSettings.Get("DatabasePath"));

        /// <summary>True when the program uses the user's own database (DM Tools), not a path set in its configuration.</summary>
        public static bool IsUserDatabase => string.Equals(Path.GetFullPath(DatabasePath), Path.GetFullPath(UserDatabasePath), StringComparison.OrdinalIgnoreCase);

        private static string Resolve(string setting)
        {
            if (string.IsNullOrWhiteSpace(setting)) return UserDatabasePath;
            string path = Environment.ExpandEnvironmentVariables(setting.Trim());
            return Path.IsPathRooted(path) ? path : Path.GetFullPath(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, path));
        }
    }
}
