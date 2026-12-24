namespace DMTools.Core.StatBlocks;

/// <summary>Which fonts a stat block page uses for its Georgia text.</summary>
public enum StatBlockFonts
{
    /// <summary>The computer's Georgia (Windows and macOS have it; other systems fall back to another serif font).</summary>
    System,

    /// <summary>
    /// Gelasio, which has Georgia's measurements, built into the page: the stat block reads the same on every system.
    /// The page is about 800 KB bigger.
    /// </summary>
    Embedded,
}
