using System.Text.RegularExpressions;
using AwesomeAssertions;
using Xunit;

namespace SYT.NPKTools.IntegrationTests;

/// <summary>
/// The commands in the documentation that install the packages.
/// </summary>
/// <remarks>
/// They name the version, because NuGet takes no preview without being told, and with <c>--prerelease</c> a reader gets another
/// one than the page is about. So a release has to change them all, and this is what notices one that was left behind.
/// </remarks>
public class InstallCommandTests
{
    /// <summary>
    /// Every page that installs something names the version in the project files, which is the one the tag releases.
    /// </summary>
    [Theory]
    [InlineData("README.md")]
    [InlineData("docs/guide.md")]
    [InlineData("docs/migrating.md")]
    [InlineData("docs/your-page.md")]
    [InlineData("samples/README.md")]
    [InlineData("src/SYT.NPKTools.Blazor/README.md")]
    [Trait("Category", "Integration")]
    public void EveryPage_InstallsTheVersionOfThisCommit(string page)
    {
        string[] commands = [.. Regex.Matches(Read(page), @"dotnet add package SYT\..*").Select(match => match.Value.TrimEnd())];

        commands.Should().NotBeEmpty();
        commands.Should().OnlyContain(command =>
            command == $"dotnet add package SYT.NPKTools --version {Library}"
            || command == $"dotnet add package SYT.NPKTools.DependencyInjection --version {Library}"
            || command == $"dotnet add package SYT.NPKTools.Blazor --version {Components}");
    }

    /// <summary>
    /// The README is also the page of the package on NuGet, and says which version it is about.
    /// </summary>
    [Theory]
    [InlineData("README.md", "> **This is `{0}`**")]
    [InlineData("SECURITY.md", "| `SYT.NPKTools`, `SYT.NPKTools.DependencyInjection` | {0} | Yes |")]
    [InlineData("CHANGELOG.md", "## [{0}] - 20")]
    [Trait("Category", "Integration")]
    public void ThePage_SaysWhichVersionItIsAbout(string page, string line) =>
        Read(page).Contains(string.Format(null, line, Library), StringComparison.Ordinal).Should().BeTrue();

    private static string Library => Version("src/Directory.Build.props");

    private static string Components => Version("src/SYT.NPKTools.Blazor/SYT.NPKTools.Blazor.csproj");

    private static string Version(string project) => Regex.Match(Read(project), "<Version>(.+)</Version>").Groups[1].Value;

    private static string Read(string file)
    {
        using StreamReader reader = new(typeof(InstallCommandTests).Assembly.GetManifestResourceStream(file)!);
        return reader.ReadToEnd();
    }
}
