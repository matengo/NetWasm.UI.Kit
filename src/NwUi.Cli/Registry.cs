using System.Reflection;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;

namespace NwUi.Cli;

/// <summary>A component's component.json (schemas/component.schema.json).</summary>
internal sealed record ComponentManifest(
    string Name,
    string Title,
    string Description,
    string[] Files,
    ComponentDependencies Dependencies,
    string[] RegistryDependencies);

internal sealed record ComponentDependencies(string[] Nuget);

internal sealed record RegistryFile(string Path, string Content);

internal sealed record RegistryItem(ComponentManifest Manifest, IReadOnlyList<RegistryFile> Files);

/// <summary>The Kit's components and tokens, embedded in this assembly.</summary>
internal sealed class Registry
{
    /// <summary>The namespace the components are written in, which <c>add</c> replaces with the app's.</summary>
    public const string SourceNamespace = "NwUi.Kit";

    private static readonly JsonSerializerOptions Json = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        WriteIndented = true,
        NewLine = "\n",
    };

    private readonly SortedDictionary<string, RegistryItem> items = new(StringComparer.Ordinal);

    private Registry()
    {
        var assembly = typeof(Registry).Assembly;
        Version = assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()!.InformationalVersion.Split('+')[0];
        NwUiRange = assembly.GetCustomAttributes<AssemblyMetadataAttribute>().Single(a => a.Key == "NwUiVersion").Value!;
        KitCss = Read("registry/kit.css");
        License = string.Join(
            "\n\n",
            "The components in this folder come from NwUi.Kit (https://github.com/matengo/NetWasm.UI.Kit).\nKeep this file next to them.",
            Read("registry/LICENSE").Trim(),
            Read("registry/THIRD-PARTY-NOTICES.md").Trim()) + "\n";

        const string prefix = "registry/components/";
        var resources = assembly.GetManifestResourceNames()
            .Where(n => n.StartsWith(prefix, StringComparison.Ordinal))
            .ToDictionary(n => n[prefix.Length..].Replace('\\', '/'), StringComparer.Ordinal);
        foreach (var (path, resource) in resources.Where(r => r.Key.EndsWith("/component.json", StringComparison.Ordinal)))
        {
            var manifest = JsonSerializer.Deserialize<ComponentManifest>(Read(resource), Json)!;
            var folder = path[..(path.LastIndexOf('/') + 1)];
            items.Add(manifest.Name, new(manifest, [.. manifest.Files.Select(f => new RegistryFile(folder + f, Read(resources[folder + f])))]));
        }
    }

    public static Registry Instance { get; } = new();

    /// <summary>The Kit's version, which is also the version of NwUi.Tailwind it was built with.</summary>
    public string Version { get; }

    /// <summary>The NwUi versions the components work with, as a NuGet range.</summary>
    public string NwUiRange { get; }

    public string KitCss { get; }

    public string License { get; }

    public IEnumerable<RegistryItem> Items => items.Values;

    /// <summary>Finds a component by name. <c>alert-dialog</c>, <c>AlertDialog</c> and <c>alertdialog</c> are the same.</summary>
    public RegistryItem? Find(string name) => items.GetValueOrDefault(name.Replace("-", "").ToLowerInvariant());

    /// <summary>The components and everything they depend on, dependencies first.</summary>
    public IReadOnlyList<RegistryItem> WithDependencies(IEnumerable<RegistryItem> roots)
    {
        var result = new List<RegistryItem>();
        var seen = new HashSet<string>();
        foreach (var root in roots)
        {
            Visit(root);
        }

        return result;

        void Visit(RegistryItem item)
        {
            if (!seen.Add(item.Manifest.Name))
            {
                return;
            }

            foreach (var dependency in item.Manifest.RegistryDependencies)
            {
                Visit(items[dependency]);
            }

            result.Add(item);
        }
    }

    /// <summary>The version of a package this Kit is made for: its own for the ones released with it, otherwise NwUi's range.</summary>
    public string PackageVersion(string id) => id is "NwUi.Icons" or "NwUi.Tailwind" ? Version : NwUiRange;

    public static string WithNamespace(string source, string ns) =>
        Regex.Replace(source, @"(?<![\w.])NwUi\.Kit(?!\w)", ns);

    /// <summary>Writes the registry as static JSON: index.json, one file per component, and kit.css.</summary>
    public void WriteJson(string directory)
    {
        Directory.CreateDirectory(directory);
        File.WriteAllText(Path.Combine(directory, "kit.css"), KitCss);
        File.WriteAllText(Path.Combine(directory, "index.json"), JsonSerializer.Serialize(new
        {
            version = Version,
            @namespace = SourceNamespace,
            nwUi = NwUiRange,
            styles = new[] { "kit.css" },
            items = Items.Select(i => new
            {
                name = i.Manifest.Name,
                title = i.Manifest.Title,
                description = i.Manifest.Description,
                url = i.Manifest.Name + ".json",
            }),
        }, Json));
        foreach (var item in Items)
        {
            var m = item.Manifest;
            File.WriteAllText(Path.Combine(directory, m.Name + ".json"), JsonSerializer.Serialize(new
            {
                name = m.Name,
                title = m.Title,
                description = m.Description,
                version = Version,
                @namespace = SourceNamespace,
                dependencies = new { nuget = m.Dependencies.Nuget.ToDictionary(p => p, PackageVersion) },
                registryDependencies = m.RegistryDependencies,
                files = item.Files,
            }, Json));
        }
    }

    private static string Read(string resource)
    {
        using var reader = new StreamReader(typeof(Registry).Assembly.GetManifestResourceStream(resource)!);
        return reader.ReadToEnd().Replace("\r\n", "\n");
    }
}
