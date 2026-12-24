using DMTools.Infrastructure.Linux;

namespace DMTools.Infrastructure.Tests.Linux;

public sealed class LinuxPackageCommandTests
{
    [Theory]
    [InlineData("ID=ubuntu\nID_LIKE=debian\n", "sudo apt install libwebkit2gtk-4.1-0")]
    [InlineData("ID=linuxmint\nID_LIKE=\"ubuntu debian\"\n", "sudo apt install libwebkit2gtk-4.1-0")]
    [InlineData("ID=fedora\n", "sudo dnf install webkit2gtk4.1")]
    [InlineData("ID=\"rocky\"\nID_LIKE=\"rhel centos fedora\"\n", "sudo dnf install webkit2gtk4.1")]
    [InlineData("ID=manjaro\nID_LIKE=arch\n", "sudo pacman -S webkit2gtk-4.1")]
    [InlineData("ID=\"opensuse-tumbleweed\"\nID_LIKE=\"opensuse suse\"\n", "sudo zypper install libwebkit2gtk-4_1-0")]
    public void The_command_follows_the_distribution_or_the_one_it_is_like(string osRelease, string command) =>
        Assert.Equal(command, LinuxPackageCommand.ForWebKitGtk(osRelease));

    [Theory]
    [InlineData("ID=nixos\n")]
    [InlineData("ID=fedora\nVARIANT_ID=silverblue\n")]
    [InlineData("ID=steamos\nID_LIKE=arch\n")]
    [InlineData("")]
    public void An_unknown_or_read_only_system_gets_the_general_advice(string osRelease) =>
        Assert.Equal(LinuxPackageCommand.General, LinuxPackageCommand.ForWebKitGtk(osRelease));

    [Fact]
    public void Only_Linux_has_a_command() =>
        Assert.Equal(OperatingSystem.IsLinux(), LinuxPackageCommand.ForThisComputer() is not null);
}
