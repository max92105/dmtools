using System;
using System.Windows;
using DMTools.Core;
using DMTools.Infrastructure.Processes;
using Velopack;

namespace DMTools
{
    /// <summary>
    /// Where DM Tools starts. Velopack, which installs and updates DM Tools, runs the program with its own arguments
    /// during an install, an update or an uninstall: <see cref="VelopackApp.Run"/> handles those runs and exits, so it
    /// comes before anything else, WPF included. Then only one DM Tools may run (this app or the new one, on the same
    /// data).
    /// </summary>
    public static class Program
    {
        [STAThread]
        public static void Main()
        {
            VelopackApp.Build().Run();

            using (SingleInstanceLock oneAtATime = SingleInstanceLock.TryTake(UserFolders.ForCurrentUser().Root))
            {
                if (oneAtATime == null)
                {
                    MessageBox.Show(
                        "DM Tools is already open (this app, or the new DM Tools): both work on your data, so only one runs at a time.\n\nClose it, then start DM Tools again.",
                        "DM Tools", MessageBoxButton.OK, MessageBoxImage.Information);
                    return;
                }

                App app = new App();
                app.InitializeComponent();
                app.Run();
            }
        }
    }
}
