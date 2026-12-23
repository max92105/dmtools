using Data.Constants;
using DatabaseCreationTool.Migrations;
using LiteDB;
using System;
using System.IO;
using System.Linq;
using System.Windows;

namespace DMTools.Helpers
{
    /// <summary>
    /// Prepares the user's database when DM Tools starts:
    /// <list type="number">
    /// <item>On first launch, creates it from the database of an earlier DM Tools (C:\Program Files\DMTools), or else from
    /// the one installed with the app (Database\DmToolDatabase.db next to the program).</item>
    /// <item>After an update of DM Tools, applies the migrations the database doesn't have yet. They add new data and
    /// structure and never overwrite what the user changed (see DataMigrations\README.md). A copy of the database is
    /// kept first, as DmToolDatabase.before-update.db.</item>
    /// </list>
    /// </summary>
    public static class DatabaseSetup
    {
        public static void Prepare()
        {
            string path = DatabaseInfo.DatabasePath;
            try
            {
                if (!File.Exists(path) && !CreateDatabase(path)) return;
                ApplyNewMigrations(path);
            }
            catch (Exception ex)
            {
                MessageBox.Show("DM Tools could not prepare its database:\n" + path + "\n\n" + ex.Message,
                    "DM Tools", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private static bool CreateDatabase(string path)
        {
            string source = DatabaseInfo.IsUserDatabase && File.Exists(DatabaseInfo.LegacyDatabasePath)
                ? DatabaseInfo.LegacyDatabasePath
                : File.Exists(DatabaseInfo.ShippedDatabasePath) ? DatabaseInfo.ShippedDatabasePath : null;
            if (source == null)
            {
                MessageBox.Show("The database installed with DM Tools is missing:\n" + DatabaseInfo.ShippedDatabasePath
                    + "\n\nDM Tools will start with an empty database. Reinstall DM Tools to get its content.",
                    "DM Tools", MessageBoxButton.OK, MessageBoxImage.Warning);
                return true;
            }

            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.Copy(source, path);
            File.SetAttributes(path, FileAttributes.Normal); // an installed file may be read only
            return true;
        }

        private static void ApplyNewMigrations(string path)
        {
            int pending;
            using (var db = new LiteDatabase(path)) pending = Runner(db).Pending(skipSourceFiles: true).Count;
            if (pending == 0) return;

            File.Copy(path, Path.Combine(Path.GetDirectoryName(path), Path.GetFileNameWithoutExtension(path) + ".before-update.db"), overwrite: true);
            using (var db = new LiteDatabase(path)) Runner(db).MigrateUp(skipSourceFiles: true);
        }

        private static LiteDbMigrationRunner Runner(LiteDatabase db)
        {
            var runner = new LiteDbMigrationRunner(db) { Log = message => System.Diagnostics.Debug.WriteLine(message) };
            runner.LoadMigrations();
            return runner;
        }
    }
}
