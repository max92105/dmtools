using System;
using Velopack;

namespace DMTools
{
    /// <summary>
    /// Where DM Tools starts. Velopack, which installs and updates DM Tools, runs the program with its own arguments
    /// during an install, an update or an uninstall: <see cref="VelopackApp.Run"/> handles those runs and exits, so it
    /// comes before anything else, WPF included.
    /// </summary>
    public static class Program
    {
        [STAThread]
        public static void Main()
        {
            VelopackApp.Build().Run();

            App app = new App();
            app.InitializeComponent();
            app.Run();
        }
    }
}
