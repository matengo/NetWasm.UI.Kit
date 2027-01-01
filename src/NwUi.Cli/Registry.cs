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
    string[] RegistryDependencies,
    string[]? Keywords = null);

internal sealed record ComponentDependencies(string[] Nuget);

internal sealed record RegistryFile(string Path, string Content);

internal sealed record RegistryItem(ComponentManifest Manifest, IReadOnlyList<RegistryFile> Files);

/// <summary>A registry's registry.json: what component.json files leave out because it is the same for all of them.</summary>
internal sealed record RegistryManifest(string Namespace, string Version, string? NwUi, Dictionary<string, string>? Packages);

/// <summary>A component as published: everything needed to install it, in one JSON file.</summary>
internal sealed record PublishedComponent(
    string Name,
    string Title,
    string Description,
    string Version,
    string Namespace,
    string NwUi,
    PublishedDependencies Dependencies,
    string[] RegistryDependencies,
    RegistryFile[] Files,
    string? License);

/// <summary>NuGet packages and their versions or version ranges.</summary>
internal sealed record PublishedDependencies(Dictionary<string, string> Nuget);

/// <summary>A published registry's index.json.</summary>
internal sealed record PublishedIndex(string Version, string Namespace, string NwUi, string[] Styles, PublishedIndexItem[] Items);

internal sealed record PublishedIndexItem(string Name, string Title, string Description, string Url);

/// <summary>Components from source: the Kit's, embedded in this assembly, or a folder to publish.</summary>
internal sealed class Registry
{
    public static readonly JsonSerializerOptions Json = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        WriteIndented = true,
        NewLine = "\n",
    };

    private readonly SortedDictionary<string, RegistryItem> items = new(StringComparer.Ordinal);
    private readonly Dictionary<string, string> packages = [];

    /// <param name="files">The component folders' files by relative path, and how to read them.</param>
    private Registry(IReadOnlyDictionary<string, Func<string>> files)
    {
        foreach (var (path, read) in files.Where(r => r.Key.EndsWith("/component.json", StringComparison.Ordinal)))
        {
            var manifest = ReadJson<ComponentManifest>(path, read());
            var folder = path[..(path.LastIndexOf('/') + 1)];
            var title = folder.TrimEnd('/').Split('/')[^1];
            if (manifest is not { Name: not null, Title: not null, Description: not null, Files.Length: > 0, Dependencies.Nuget: not null, RegistryDependencies: not null }
                || manifest.Title != title || manifest.Name != title.ToLowerInvariant())
            {
                throw new CliException($"{path} does not follow component.schema.json, or its name and title are not the folder's.");
            }

            items.Add(manifest.Name, new(manifest, [.. manifest.Files.Select(f => files.TryGetValue(folder + f, out var content)
                ? new RegistryFile(title + "/" + f, content())
                : throw new CliException($"{path} lists {f}, which is not there."))]));
        }
    }

    public static Registry Instance { get; } = Embedded();

    /// <summary>The components' version. The Kit's is also the version of the packages released with it.</summary>
    public string Version { get; private init; } = "";

    /// <summary>The namespace the components are written in, which <c>add</c> replaces with the app's.</summary>
    public string SourceNamespace { get; private init; } = "";

    /// <summary>The NwUi versions the components work with, as a NuGet range.</summary>
    public string NwUiRange { get; private init; } = "";

    /// <summary>The version of NwUi's templates to create apps with.</summary>
    public string NwUiToolsVersion { get; private init; } = "";

    /// <summary>The design tokens. Only the Kit has them.</summary>
    public string KitCss { get; private init; } = "";

    public string? License { get; private init; }

    public IEnumerable<RegistryItem> Items => items.Values;

    /// <summary>Reads a folder with a registry.json and, at any depth, a folder with a component.json for each component.</summary>
    public static Registry FromFolder(string folder)
    {
        var manifestPath = Path.Combine(folder, "registry.json");
        if (!File.Exists(manifestPath))
        {
            throw new CliException($"{manifestPath} is missing. It needs \"namespace\" and \"version\"; see docs/registry.md.");
        }

        var manifest = ReadJson<RegistryManifest>(manifestPath, File.ReadAllText(manifestPath));
        if (string.IsNullOrEmpty(manifest.Namespace) || string.IsNullOrEmpty(manifest.Version))
        {
            throw new CliException($"{manifestPath} needs \"namespace\" and \"version\".");
        }

        var files = new Dictionary<string, Func<string>>(StringComparer.Ordinal);
        foreach (var file in Directory.EnumerateFiles(folder, "component.json", SearchOption.AllDirectories)
            .Where(f => !Path.GetRelativePath(folder, f).Split('/', '\\').Any(s => s is "bin" or "obj"))
            .SelectMany(f => Directory.EnumerateFiles(Path.GetDirectoryName(f)!)))
        {
            files[Path.GetRelativePath(folder, file).Replace('\\', '/')] = () => File.ReadAllText(file).Replace("\r\n", "\n");
        }

        var license = Path.Combine(folder, "LICENSE");
        var result = new Registry(files)
        {
            Version = manifest.Version,
            SourceNamespace = manifest.Namespace,
            NwUiRange = manifest.NwUi ?? Instance.NwUiRange,
            License = File.Exists(license) ? File.ReadAllText(license).Replace("\r\n", "\n") : null,
        };
        foreach (var (id, version) in manifest.Packages ?? [])
        {
            result.packages[id] = version;
        }

        if (result.items.Count == 0)
        {
            throw new CliException($"There is no component.json in a folder under {folder}.");
        }

        foreach (var item in result.Items)
        {
            foreach (var dependency in item.Manifest.RegistryDependencies.Where(d =>
                d.StartsWith("@nwui/", StringComparison.Ordinal) ? Instance.Find(d["@nwui/".Length..]) is null : !result.items.ContainsKey(d)))
            {
                throw new CliException($"{item.Manifest.Name} depends on {dependency}, which is not a component here. The Kit's are called @nwui/<name>.");
            }

            // What an app would refuse should fail here instead.
            Catalog.Validate(result.Publish(item), item.Manifest.Name, folder);
        }

        return result;
    }

    /// <summary>Finds a component by name. <c>alert-dialog</c>, <c>AlertDialog</c> and <c>alertdialog</c> are the same.</summary>
    public RegistryItem? Find(string name) => items.GetValueOrDefault(NormalizeName(name));

    public static string NormalizeName(string name) => name.Replace("-", "").ToLowerInvariant();

    /// <summary>Whether a package is one the Kit's components use, so that the Kit decides its version.</summary>
    public bool Uses(string package) => items.Values.Any(i => i.Manifest.Dependencies.Nuget.Contains(package));

    /// <summary>The version or range of a package: the Kit's own version for the ones released with it, the range of a package with its own versions, otherwise NwUi's range.</summary>
    public string PackageVersion(string id)
    {
        if (this == Instance)
        {
            return id is "NwUi.Icons" or "NwUi.Tailwind" ? Version : packages.GetValueOrDefault(id, NwUiRange);
        }

        return packages.TryGetValue(id, out var version) ? version
            : id == "NwUi" ? NwUiRange
            : Instance.Uses(id) ? Instance.PackageVersion(id)
            : throw new CliException($"A component uses {id}. Give its version under \"packages\" in registry.json.");
    }

    public PublishedComponent Publish(RegistryItem item) => new(
        item.Manifest.Name,
        item.Manifest.Title,
        item.Manifest.Description,
        Version,
        SourceNamespace,
        NwUiRange,
        new(item.Manifest.Dependencies.Nuget.ToDictionary(p => p, PackageVersion)),
        item.Manifest.RegistryDependencies,
        [.. item.Files],
        License);

    /// <summary>Writes the registry as static JSON: index.json, one file per component, and the Kit's kit.css.</summary>
    public void WriteJson(string directory)
    {
        Directory.CreateDirectory(directory);
        if (KitCss.Length > 0)
        {
            File.WriteAllText(Path.Combine(directory, "kit.css"), KitCss);
        }

        Write("index.json", new PublishedIndex(
            Version,
            SourceNamespace,
            NwUiRange,
            KitCss.Length > 0 ? ["kit.css"] : [],
            [.. Items.Select(i => new PublishedIndexItem(i.Manifest.Name, i.Manifest.Title, i.Manifest.Description, i.Manifest.Name + ".json"))]));
        foreach (var item in Items)
        {
            Write(item.Manifest.Name + ".json", Publish(item));
        }

        void Write<T>(string file, T value) =>
            File.WriteAllText(Path.Combine(directory, file), JsonSerializer.Serialize(value, Json) + "\n");
    }

    public static T ReadJson<T>(string source, string json)
    {
        try
        {
            return JsonSerializer.Deserialize<T>(json, Json) ?? throw new CliException($"{source} is empty.");
        }
        catch (JsonException e)
        {
            throw new CliException($"{source} is not valid: {e.Message}");
        }
    }

    private static Registry Embedded()
    {
        const string prefix = "registry/components/";
        var assembly = typeof(Registry).Assembly;
        var metadata = assembly.GetCustomAttributes<AssemblyMetadataAttribute>().ToDictionary(a => a.Key, a => a.Value!);
        return new(assembly.GetManifestResourceNames()
            .Where(n => n.StartsWith(prefix, StringComparison.Ordinal))
            .ToDictionary(n => n[prefix.Length..].Replace('\\', '/'), n => (Func<string>)(() => Read(n)), StringComparer.Ordinal))
        {
            Version = assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()!.InformationalVersion.Split('+')[0],
            SourceNamespace = "NwUi.Kit",
            NwUiRange = metadata["NwUiVersion"],
            NwUiToolsVersion = metadata["NwUiToolsVersion"],
            packages = { ["NwUi.Contrib.Virtualization"] = metadata["NwUiVirtualizationVersion"] },
            KitCss = Read("registry/kit.css"),
            License = string.Join(
                "\n\n",
                "The components in this folder come from NwUi.Kit (https://github.com/matengo/NetWasm.UI.Kit).\nKeep this file next to them.",
                Read("registry/LICENSE").Trim(),
                Read("registry/THIRD-PARTY-NOTICES.md").Trim()) + "\n",
        };
    }

    internal static string Read(string resource)
    {
        using var reader = new StreamReader(typeof(Registry).Assembly.GetManifestResourceStream(resource)!);
        return reader.ReadToEnd().Replace("\r\n", "\n");
    }
}