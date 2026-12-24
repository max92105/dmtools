using System.Globalization;

namespace DMTools.TestKit;

/// <summary>
/// Runs code in a fixed culture (sorting and formatting differ between machines), then restores the previous one.
/// The culture flows with the async context, so it only affects the test that creates the scope.
/// </summary>
public sealed class CultureScope : IDisposable
{
    private readonly CultureInfo _previousCulture = CultureInfo.CurrentCulture;
    private readonly CultureInfo _previousUiCulture = CultureInfo.CurrentUICulture;

    private CultureScope(CultureInfo culture)
    {
        CultureInfo.CurrentCulture = culture;
        CultureInfo.CurrentUICulture = culture;
    }

    /// <summary>The culture the regression baseline was recorded in.</summary>
    public static CultureScope English() => new(CultureInfo.GetCultureInfo("en-US"));

    /// <summary>A culture that writes "0,25": where a number written with the current culture shows.</summary>
    public static CultureScope French() => new(CultureInfo.GetCultureInfo("fr-FR"));

    public void Dispose()
    {
        CultureInfo.CurrentCulture = _previousCulture;
        CultureInfo.CurrentUICulture = _previousUiCulture;
    }
}
