using System.Text.Json;

namespace NwUi.Kit.Tests;

/// <summary>
/// Checks every Components/*/component.json against its folder, so a future registry (dotnet nwui add) can rely on it.
/// </summary>
public class ComponentManifestTests
{
    private static readonly string ComponentsDir = Path.Combine(FindRepoRoot(), "src", "NwUi.Kit", "Components");

    public static TheoryData<string> Components()
    {
        var data = new TheoryData<string>();
        foreach (var dir in Directory.GetDirectories(ComponentsDir).OrderBy(d => d, StringComparer.Ordinal))
        {
            data.Add(Path.GetFileName(dir));
        }

        return data;
    }

    [Theory]
    [MemberData(nameof(Components))]
    public void Manifest_matches_its_folder(string component)
    {
        var dir = Path.Combine(ComponentsDir, component);
        var path = Path.Combine(dir, "component.json");
        Assert.True(File.Exists(path), $"{component} has no component.json");

        using var doc = JsonDocument.Parse(File.ReadAllText(path));
        var root = doc.RootElement;

        Assert.Equal(component.ToLowerInvariant(), root.GetProperty("name").GetString());
        Assert.Equal(component, root.GetProperty("title").GetString());
        Assert.False(string.IsNullOrWhiteSpace(root.GetProperty("description").GetString()));

        var listed = root.GetProperty("files").EnumerateArray().Select(f => f.GetString()!).ToList();
        var actual = Directory.GetFiles(dir).Select(Path.GetFileName).Where(f => f != "component.json").ToList();
        Assert.Equal(actual.OrderBy(f => f, StringComparer.Ordinal), listed.OrderBy(f => f, StringComparer.Ordinal));

        var source = string.Concat(listed.Select(f => File.ReadAllText(Path.Combine(dir, f))));
        var nuget = root.GetProperty("dependencies").GetProperty("nuget").EnumerateArray().Select(n => n.GetString()).ToList();
        Assert.Contains("NwUi", nuget);
        Assert.Equal(source.Contains("NetWasm.UI.Primitives", StringComparison.Ordinal), nuget.Contains("NwUi.Primitives"));

        foreach (var dependency in root.GetProperty("registryDependencies").EnumerateArray().Select(d => d.GetString()!))
        {
            Assert.True(
                Directory.GetDirectories(ComponentsDir).Any(d => Path.GetFileName(d).ToLowerInvariant() == dependency),
                $"{component} depends on unknown component '{dependency}'");
        }
    }

    [Fact]
    public void Every_component_source_file_declares_the_kit_namespace()
    {
        foreach (var file in Directory.GetFiles(ComponentsDir, "*.*", SearchOption.AllDirectories).Where(f => f.EndsWith(".nwui") || f.EndsWith(".cs")))
        {
            var text = File.ReadAllText(file);
            Assert.True(
                text.Contains("@namespace NwUi.Kit\n", StringComparison.Ordinal) || text.Contains("@namespace NwUi.Kit\r\n", StringComparison.Ordinal) || text.Contains("namespace NwUi.Kit;", StringComparison.Ordinal),
                $"{Path.GetFileName(file)} must be in namespace NwUi.Kit");
        }
    }

    private static string FindRepoRoot()
    {
        for (var dir = new DirectoryInfo(AppContext.BaseDirectory); dir is not null; dir = dir.Parent)
        {
            if (File.Exists(Path.Combine(dir.FullName, "NetWasm.UI.Kit.slnx")))
            {
                return dir.FullName;
            }
        }

        throw new InvalidOperationException("Could not find NetWasm.UI.Kit.slnx above " + AppContext.BaseDirectory);
    }
}
