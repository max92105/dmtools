using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;

namespace DMTools.App.Tests;

public sealed class ThemeTests(HeadlessSession session)
{
    [Fact]
    public Task The_book_font_is_Gelasio_built_into_the_app() => session.RunAsync(() =>
    {
        var font = (FontFamily)Application.Current!.FindResource("BookFont")!;

        Assert.True(FontManager.Current.TryGetGlyphTypeface(new Typeface(font), out GlyphTypeface? regular));
        Assert.Equal("Gelasio", regular!.FamilyName);
    });

    [Theory]
    [InlineData(FontWeight.Bold, FontStyle.Normal)]
    [InlineData(FontWeight.Normal, FontStyle.Italic)]
    [InlineData(FontWeight.Bold, FontStyle.Italic)]
    public Task Bold_and_italic_come_from_their_own_font_files(FontWeight weight, FontStyle style) => session.RunAsync(() =>
    {
        var font = (FontFamily)Application.Current!.FindResource("BookFont")!;

        Assert.True(FontManager.Current.TryGetGlyphTypeface(new Typeface(font, style, weight), out GlyphTypeface? face));
        Assert.Equal(weight, face!.Weight);
        Assert.Equal(style, face.Style);
    });
}
