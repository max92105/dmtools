namespace DMTools.Core.Books;

/// <summary>What the person exporting a book chooses: its title, the footer of its pages and an introduction.</summary>
/// <param name="Title">Shown on top of the first page.</param>
/// <param name="Footer">Printed at the bottom of every page.</param>
/// <param name="Intro">Printed under the title with a drop cap; empty for none.</param>
public sealed record BookOptions(string Title, string Footer, string Intro = "");
