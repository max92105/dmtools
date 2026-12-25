namespace DMTools.Presentation.Files;

/// <summary>A kind of file the app saves: its name in the file dialogs and its extension (with the dot).</summary>
public sealed record FileKind(string Name, string Extension)
{
    public static readonly FileKind MonsterArchive = new("DM Tools monsters", Core.Monsters.MonsterArchive.FileExtension);

    public static readonly FileKind Pdf = new("PDF document", ".pdf");
}
