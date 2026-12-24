using System.Reflection;

namespace DMTools.Core;

/// <summary>
/// Files built into DMTools.Core (templates, fonts, images), found by their path in the project: nothing has to be
/// found next to the program, on any system.
/// </summary>
internal static class EmbeddedFiles
{
    private static readonly Assembly CoreAssembly = typeof(EmbeddedFiles).Assembly;

    /// <param name="path">The file's path in the project, with '/': "Books/Template/book.css".</param>
    public static bool Exists(string path) => CoreAssembly.GetManifestResourceInfo(ResourceName(path)) is not null;

    public static string ReadText(string path)
    {
        using var reader = new StreamReader(Open(path));
        return reader.ReadToEnd();
    }

    public static byte[] ReadBytes(string path)
    {
        using Stream stream = Open(path);
        using var bytes = new MemoryStream();
        stream.CopyTo(bytes);
        return bytes.ToArray();
    }

    private static Stream Open(string path) =>
        CoreAssembly.GetManifestResourceStream(ResourceName(path))
        ?? throw new FileNotFoundException($"{path} is not built into DMTools.Core.", path);

    // The build names a resource after the project's namespace and the file's folders, separated by dots.
    private static string ResourceName(string path) => "DMTools.Core." + path.Replace('/', '.');
}
