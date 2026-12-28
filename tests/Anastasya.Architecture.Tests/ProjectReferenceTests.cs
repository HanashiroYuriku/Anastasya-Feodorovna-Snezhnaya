namespace Anastasya.Architecture.Tests;

// Host -> module Infrastructure -> Application -> Domain -> Shared.Domain
// A module may use another module only through its Contracts project
public class ProjectReferenceTests
{
    private const string Host = "Anastasya.Api";
    private const string SharedPrefix = "Anastasya.Shared.";
    private const string ModulePrefix = "Anastasya.Modules.";

    private static readonly IReadOnlyList<SourceProject> _projects = SourceProject.LoadAll();

    public static TheoryData<string> ProjectNames => new(_projects.Select(p => p.Name));

    [Theory]
    [MemberData(nameof(ProjectNames))]
    public void Project_ReferencesOnlyAllowedProjects(string projectName)
    {
        var project = _projects.Single(p => p.Name == projectName);

        var forbidden = project.ProjectReferences.Where(r => !IsAllowed(projectName, r)).ToList();

        Assert.True(forbidden.Count == 0,
            $"{projectName} must not reference: {string.Join(", ", forbidden)}");
    }

    // Domain holds business rules and Contracts is shared with other modules: both stay free of libraries
    [Theory]
    [MemberData(nameof(ProjectNames))]
    public void DomainAndContracts_HaveNoPackagesOrFrameworks(string projectName)
    {
        var project = _projects.Single(p => p.Name == projectName);
        if (LayerOf(projectName) is not ("Domain" or "Contracts"))
        {
            return;
        }

        Assert.Empty(project.ExternalReferences);
    }

    [Theory]
    [MemberData(nameof(ProjectNames))]
    public void Application_DoesNotUseEntityFrameworkOrAspNetCore(string projectName)
    {
        var project = _projects.Single(p => p.Name == projectName);
        if (LayerOf(projectName) is not "Application")
        {
            return;
        }

        Assert.DoesNotContain(project.ExternalReferences, r =>
            r.Contains("EntityFrameworkCore", StringComparison.Ordinal)
            || r.StartsWith("Npgsql", StringComparison.Ordinal)
            || r.StartsWith("Microsoft.AspNetCore", StringComparison.Ordinal));
    }

    private static bool IsAllowed(string from, string to)
    {
        if (from == Host)
        {
            return to.StartsWith(SharedPrefix, StringComparison.Ordinal)
                || (IsModule(to) && LayerOf(to) == "Infrastructure");
        }

        if (from.StartsWith(SharedPrefix, StringComparison.Ordinal))
        {
            return to.StartsWith(SharedPrefix, StringComparison.Ordinal) && IsLowerLayer(from, to);
        }

        if (!IsModule(from))
        {
            throw new InvalidOperationException($"{from} does not follow the project naming convention.");
        }

        var layer = LayerOf(from);
        if (layer == "Contracts")
        {
            return false;
        }

        if (to.StartsWith(SharedPrefix, StringComparison.Ordinal))
        {
            return LayerOf(to) == layer || IsLowerLayer(from, to);
        }

        if (!IsModule(to))
        {
            return false;
        }

        // Contracts of any module, its own included, but never from Domain
        if (LayerOf(to) == "Contracts")
        {
            return layer != "Domain";
        }

        return ModuleOf(from) == ModuleOf(to) && IsLowerLayer(from, to);
    }

    private static bool IsLowerLayer(string from, string to) => Rank(to) < Rank(from);

    private static int Rank(string project) => LayerOf(project) switch
    {
        "Domain" => 0,
        "Application" => 1,
        "Infrastructure" => 2,
        var layer => throw new InvalidOperationException($"{project} has an unknown layer: {layer}."),
    };

    private static bool IsModule(string project) => project.StartsWith(ModulePrefix, StringComparison.Ordinal);

    private static string ModuleOf(string project) => project.Split('.')[2];

    private static string LayerOf(string project) => project.Split('.')[^1];
}
