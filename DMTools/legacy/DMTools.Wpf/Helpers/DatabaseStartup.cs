using DMTools.Persistence;
using DMTools.Persistence.Initialization;
using System;
using System.Windows;

namespace DMTools.Helpers
{
    /// <summary>
    /// Prepares the user's database when DM Tools starts (DMTools.Persistence's DatabaseInitializer: first launch,
    /// backup, new migrations) and tells the user when something went wrong.
    /// </summary>
    public static class DatabaseStartup
    {
        public static void Prepare(DatabaseInitializer initializer, DatabaseLocation location)
        {
            try
            {
                DatabaseInitializationResult result = initializer.Initialize();
                if (result.Creation == DatabaseCreation.StartedEmpty)
                {
                    MessageBox.Show("The database installed with DM Tools is missing:\n" + location.ShippedDatabasePath
                        + "\n\nDM Tools starts with an empty database:\n" + location.DatabasePath
                        + "\n\nTo get the content of DM Tools, reinstall it, close it, delete that empty database and start DM Tools again.",
                        "DM Tools", MessageBoxButton.OK, MessageBoxImage.Warning);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("DM Tools could not prepare its database:\n" + location.DatabasePath + "\n\n" + ex.Message,
                    "DM Tools", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }
}
