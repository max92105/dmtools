namespace DMTools.Core.Tests.Monsters;

/// <summary>Monster archives written by DM Tools 1.x's own code, copied next to the tests (Monsters/Archives).</summary>
internal static class RecordedArchive
{
    /// <summary>The Goblin and the Lich, exported by DM Tools 1.1: nine files, skills with their names.</summary>
    public const string DmTools11 = "dm-tools-1.1.dmtm";

    /// <summary>The Adult Red Dragon in the first version's layout: five files, skills with only their ids, statistics as text.</summary>
    public const string DmTools10 = "dm-tools-1.0.dmtm";

    public static FileStream Open(string name) => File.OpenRead(Path.Combine(AppContext.BaseDirectory, "Monsters", "Archives", name));
}
