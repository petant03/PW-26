using System.Xml.Linq;

namespace Crm.Tests.Architecture;

/// <summary>Le regole di dipendenza tra progetti, lette dai file di progetto: se qualcuno le rompe, il test fallisce.</summary>
public class ArchitectureTests
{
    private static readonly string[] Hosts = ["Crm.McpServer", "Web.App"];
    private static readonly string[] HiddenFromHosts = ["Crm.Entities", "Crm.Data", "Crm.Mapping"];

    private static string RepositoryRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "FieldServiceAgent.slnx")))
            dir = dir.Parent;
        return dir?.FullName ?? throw new InvalidOperationException("FieldServiceAgent.slnx not found above the test output.");
    }

    private static XDocument Project(string name) =>
        XDocument.Load(Path.Combine(RepositoryRoot(), "src", name, $"{name}.csproj"));

    private static IReadOnlyList<string> References(string name) =>
        Project(name).Descendants("ProjectReference")
            .Select(r => Path.GetFileNameWithoutExtension((string)r.Attribute("Include")!))
            .ToList();

    [Theory]
    [InlineData("Crm.McpServer")]
    [InlineData("Web.App")]
    public void Hosts_DisableTransitiveProjectReferences(string host) =>
        Assert.Equal("true", Project(host).Descendants("DisableTransitiveProjectReferences").Single().Value);

    [Theory]
    [InlineData("Crm.McpServer")]
    [InlineData("Web.App")]
    public void Hosts_DoNotReferenceEntitiesDataOrMapping(string host) =>
        Assert.Empty(References(host).Intersect(HiddenFromHosts));

    [Fact]
    public void Hosts_ReachTheCrmOnlyThroughServices() =>
        Assert.All(Hosts, host => Assert.Contains("Crm.Services", References(host)));

    [Fact]
    public void AgentCore_DoesNotDependOnTheCrm() =>
        Assert.DoesNotContain(References("Agent.Core"), r => r.StartsWith("Crm."));

    [Fact]
    public void Data_DoesNotReferenceServices() =>
        Assert.DoesNotContain("Crm.Services", References("Crm.Data"));

    [Fact]
    public void Shared_HasNoProjectDependencies() =>
        Assert.Empty(References("Crm.Shared"));

    [Fact]
    public void Models_DoNotReferenceEntities() =>
        Assert.DoesNotContain("Crm.Entities", References("Crm.Models"));

    [Fact]
    public void NoHost_ReferencesAgentLoopFrameworks()
    {
        string[] forbidden = ["Microsoft.SemanticKernel", "LangChain", "Microsoft.Extensions.AI", "AutoGen", "CrewAI"];
        foreach (var name in new[] { "Agent.Core", "Crm.McpServer", "Web.App", "Crm.Services" })
        {
            var packages = Project(name).Descendants("PackageReference").Select(p => (string)p.Attribute("Include")!);
            Assert.DoesNotContain(packages, p => forbidden.Any(f => p.StartsWith(f, StringComparison.OrdinalIgnoreCase)));
        }
    }
}
