namespace DMTools.Core.Tests;

public sealed class AppVersionTests
{
    [Theory]
    [InlineData("1.2.0", "1.2.0")]
    [InlineData("1.2.0-beta.1", "1.2.0-beta.1")]
    [InlineData("1.2.0+3f2c9a1b", "1.2.0")]
    [InlineData("1.2.0-test.2+3f2c9a1b", "1.2.0-test.2")]
    public void Build_metadata_is_left_out(string builtVersion, string releasedVersion) =>
        Assert.Equal(releasedVersion, AppVersion.WithoutBuildMetadata(builtVersion));

    [Fact]
    public void An_assembly_gives_the_version_it_was_built_with()
    {
        System.Reflection.Assembly assembly = typeof(AppVersion).Assembly;

        string version = AppVersion.Of(assembly);

        Assert.StartsWith(assembly.GetName().Version!.ToString(3), version, StringComparison.Ordinal);
        Assert.DoesNotContain('+', version);
    }
}
