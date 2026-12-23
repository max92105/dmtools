namespace Data.Constants
{
    /// <summary>
    /// The database the WPF data code (legacy/Controllers) works on. There is no default: the WPF app sets it at
    /// start-up from DMTools.Persistence's DatabaseLocation, and the tests set it to their own copy.
    /// </summary>
    public static class DatabaseInfo
    {
        public static string DatabasePath { get; set; }
    }
}
