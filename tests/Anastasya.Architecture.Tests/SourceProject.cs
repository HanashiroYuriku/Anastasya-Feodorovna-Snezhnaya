using System.Xml.Linq;

namespace Anastasya.Architecture.Tests;

internal sealed record SourceProject(
    string Name,
    IReadOnlyList<string> ProjectReferences,
    IReadOnlyList<string> ExternalReferences)
{
    public static IReadOnlyList<SourceProject> LoadAll()
    {
        var src = Path.Combine(FindRepositoryRoot(), "src");

        return Directory.EnumerateFiles(src, "*.csproj", SearchOption.AllDirectories)
            .Select(Load)
            .OrderBy(p => p.Name, StringComparer.Ordinal)
            .ToList();
    }

    private static SourceProject Load(string path)
    {
        var document = XDocument.Load(path);

        return new SourceProject(
            Path.GetFileNameWithoutExtension(path),
            Includes(document, "ProjectReference")
                .Select(include => Path.GetFileNameWithoutExtension(include.Replace('\\', '/')))
                .ToList(),
            Includes(document, "PackageReference")
                .Concat(Includes(document, "FrameworkReference"))
                .ToList());
    }

    private static IEnumerable<string> Includes(XDocument document, string element) =>
        document.Descendants(element).Select(e => (string?)e.Attribute("Include")).OfType<string>();

    private static string FindRepositoryRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "Anastasya.sln")))
        {
            directory = directory.Parent;
        }

        return directory?.FullName
            ?? throw new InvalidOperationException("Anastasya.sln not found above the test output folder.");
    }
}
