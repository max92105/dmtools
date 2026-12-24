namespace DMTools.Core;

/// <summary>The fonts built into DMTools.Core (Fonts/): Gelasio, a free font with Georgia's measurements (SIL OFL).</summary>
public static class EmbeddedFonts
{
    private const string Folder = "Fonts/";

    /// <summary>Gelasio's four faces: (file name, CSS weight, CSS style).</summary>
    private static readonly (string File, int Weight, string Style)[] GelasioFaces =
    [
        ("Gelasio-Regular.ttf", 400, "normal"),
        ("Gelasio-Italic.ttf", 400, "italic"),
        ("Gelasio-Bold.ttf", 700, "normal"),
        ("Gelasio-BoldItalic.ttf", 700, "italic"),
    ];

    /// <summary>
    /// CSS <c>@font-face</c> rules giving Gelasio's faces, as data: URIs, under a family name: a page that asks for that
    /// family then shows Gelasio, whatever the computer has.
    /// </summary>
    /// <param name="familyName">The family the page asks for ("Georgia").</param>
    public static string GelasioFontFaces(string familyName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(familyName);
        return string.Concat(GelasioFaces.Select(face =>
            $"@font-face{{font-family:'{familyName}';font-weight:{face.Weight};font-style:{face.Style};" +
            $"src:url('data:font/ttf;base64,{Convert.ToBase64String(EmbeddedFiles.ReadBytes(Folder + face.File))}') format('truetype');}}"));
    }
}
