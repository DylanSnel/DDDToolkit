using System.Text.RegularExpressions;

namespace DTS.DDD.Analyzers.Tests.Diagnostics;

/// <summary>
/// Fails when a public attribute class under Source/ is not named in skills/dddtoolkit. An agent reads the skill
/// before it writes code, so an attribute that the skill does not name gets written again by hand.
/// </summary>
public partial class AgentSkillTests
{
    [Fact]
    public void The_agent_skill_names_every_public_attribute()
    {
        var root = RepositoryRoot();
        var skill = string.Join(
            "\n",
            Directory.EnumerateFiles(Path.Combine(root, "skills", "dddtoolkit"), "*.md", SearchOption.AllDirectories)
                .Select(File.ReadAllText));

        var attributes = PublicAttributes(Path.Combine(root, "Source"));

        attributes.Should().NotBeEmpty("an empty list would pass without checking anything");
        attributes
            .Where(name => !Regex.IsMatch(skill, $@"\b{Regex.Escape(name)}\b"))
            .Should().BeEmpty("skills/dddtoolkit/SKILL.md or a page in its references/ must name every public attribute");
    }

    /// <summary>The names without the suffix "Attribute", as code writes them: <c>OwnOnly</c> for <c>OwnOnlyAttribute</c>.</summary>
    private static IReadOnlyList<string> PublicAttributes(string source)
        => Directory.EnumerateFiles(source, "*.cs", SearchOption.AllDirectories)
            .Where(file => !file.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}", StringComparison.Ordinal))
            .SelectMany(File.ReadLines)
            .Select(line => AttributeDeclaration().Match(line))
            .Where(match => match.Success)
            .Select(match => match.Groups["name"].Value)
            .Distinct()
            .Order(StringComparer.Ordinal)
            .ToList();

    // Matches a declaration at the start of a line. A line of an XML doc comment starts with "///" and does not match.
    [GeneratedRegex(@"^\s*public\s+(?:(?:sealed|abstract|partial)\s+)*class\s+(?<name>\w+)Attribute\b")]
    private static partial Regex AttributeDeclaration();

    private static string RepositoryRoot()
    {
        for (var directory = new DirectoryInfo(AppContext.BaseDirectory); directory is not null; directory = directory.Parent)
        {
            if (File.Exists(Path.Combine(directory.FullName, "DDDToolkit.slnx")))
            {
                return directory.FullName;
            }

            // DTS Pro has this repository as its submodule core/ and runs these tests from there.
            if (File.Exists(Path.Combine(directory.FullName, "core", "DDDToolkit.slnx")))
            {
                return Path.Combine(directory.FullName, "core");
            }
        }

        throw new DirectoryNotFoundException($"No DDDToolkit.slnx above '{AppContext.BaseDirectory}'.");
    }
}
