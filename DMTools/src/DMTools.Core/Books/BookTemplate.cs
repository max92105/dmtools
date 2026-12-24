using System.Text.RegularExpressions;

namespace DMTools.Core.Books;

/// <summary>
/// The book style (Books/Template): book.css with its fonts and images inlined as data: URIs, and book.js, which lays
/// the blocks out on pages. A page made with them needs no other file.
/// </summary>
internal static partial class BookTemplate
{
    private const string Folder = "Books/Template/";

    private static readonly Lazy<string> LazyStyles = new(() => InlineFiles(EmbeddedFiles.ReadText(Folder + "book.css")));
    private static readonly Lazy<string> LazyScript = new(() => EmbeddedFiles.ReadText(Folder + "book.js"));

    public static string Styles => LazyStyles.Value;

    public static string Script => LazyScript.Value;

    [GeneratedRegex(@"url\(\s*['""]?([^'"")]+?)['""]?\s*\)")]
    private static partial Regex CssUrl();

    /// <summary>Replaces url('file') with a data: URI. A url that is already data, or not a file of the template, is kept.</summary>
    private static string InlineFiles(string css) => CssUrl().Replace(css, match =>
    {
        string relativePath = match.Groups[1].Value;
        string path = Folder + relativePath;
        if (relativePath.StartsWith("data:", StringComparison.OrdinalIgnoreCase) || !EmbeddedFiles.Exists(path))
        {
            return match.Value;
        }

        return "url('data:" + MimeType(relativePath) + ";base64," + Convert.ToBase64String(EmbeddedFiles.ReadBytes(path)) + "')";
    });

    private static string MimeType(string path) => Path.GetExtension(path).ToUpperInvariant() switch
    {
        ".WOFF2" => "font/woff2",
        ".WOFF" => "font/woff",
        ".TTF" => "font/ttf",
        ".JPG" or ".JPEG" => "image/jpeg",
        ".PNG" => "image/png",
        ".SVG" => "image/svg+xml",
        _ => "application/octet-stream",
    };
}
