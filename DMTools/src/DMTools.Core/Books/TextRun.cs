namespace DMTools.Core.Books;

/// <summary>A piece of a paragraph, in italics or not (<see cref="BookText.Runs"/>).</summary>
public sealed record TextRun(string Text, bool IsItalic);
