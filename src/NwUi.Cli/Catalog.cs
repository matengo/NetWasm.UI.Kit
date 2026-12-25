using System.Diagnostics.CodeAnalysis;
using System.Text.RegularExpressions;

namespace NwUi.Cli;

/// <summary>
/// A component ready to be written to an app: paths are relative to the components' folder, and the source is in
/// the app's namespace.
/// </summary>
/// <param name="Name"><c>button</c> for the Kit's, <c>@acme/rating</c> for another registry's.</param>
/// <param name="Folder">Its folder: <c>Button</c>, or <c>@acme/Rating</c>.</param>
/// <param name="Dependencies">The components it uses, by their <paramref name="Name"/>.</param>
/// <param name="License">The path and text of the licence file that goes with it.</param>
internal sealed record Component(
    string Name,
    string Folder,
    string Namespace,
    IReadOnlyList<RegistryFile> Files,
    IReadOnlyList<string> Dependencies,
    IReadOnlyDictionary<string, string> Packages,
    string NwUiRange,
    RegistryFile? License)
{
    public bool IsThirdParty => Name[0] == '@';
}

/// <summary>Finds components for an app: in the Kit, and with <c>@name/</c> in the registries its nwui.json lists.</summary>
internal sealed partial class Catalog(Registry kit, KitState state, Func<Uri, string> fetch)
{
    /// <summary>The Kit's own prefix, for third-party components that use the Kit's.</summary>
    public const string KitPrefix = "@nwui/";

    private readonly Dictionary<string, Component> found = [];

    /// <summary>The name components are recorded under, whatever way the user wrote it. Fails for one that cannot exist.</summary>
    public string Resolve(string name)
    {
        if (name.StartsWith(KitPrefix, StringComparison.Ordinal))
        {
            name = name[KitPrefix.Length..];
        }

        if (!name.StartsWith('@'))
        {
            return kit.Find(name)?.Manifest.Name ?? throw new CliException($"Unknown component: {name}. See them with: dotnet nwui list");
        }

        var parts = name[1..].Split('/');
        if (parts.Length != 2 || !ComponentName().IsMatch(Registry.NormalizeName(parts[1])))
        {
            throw new CliException($"'{name}' is not a component. Write @<registry>/<component>.");
        }

        BaseUrl(parts[0]);
        return "@" + parts[0] + "/" + Registry.NormalizeName(parts[1]);
    }

    /// <summary>A component by its recorded name.</summary>
    public Component Get(string name)
    {
        if (!found.TryGetValue(name, out var component))
        {
            found[name] = component = name[0] == '@' ? Download(name) : FromKit(name);
        }

        return component;
    }

    /// <summary>The components and everything they depend on, dependencies first.</summary>
    public IReadOnlyList<Component> WithDependencies(IEnumerable<string> names)
    {
        var result = new List<Component>();
        var seen = new HashSet<string>();
        foreach (var name in names)
        {
            Visit(name);
        }

        return result;

        void Visit(string name)
        {
            if (seen.Add(name))
            {
                var component = Get(name);
                foreach (var dependency in component.Dependencies)
                {
                    Visit(dependency);
                }

                result.Add(component);
            }
        }
    }

    public PublishedIndex Index(string registry)
    {
        var url = new Uri(BaseUrl(registry), "index.json");
        var index = Registry.ReadJson<PublishedIndex>(url.ToString(), Fetch(url));
        return index.Items is not null && index.Items.All(i => i?.Name is not null)
            ? index
            : throw new CliException($"{url} is not a registry's index: it has no \"items\".");
    }

    /// <summary>Checks a registry's address, and gives it the slash that makes it a folder.</summary>
    public static Uri ParseUrl(string url)
    {
        if (!Uri.TryCreate(url.TrimEnd('/') + "/", UriKind.Absolute, out var uri)
            || !(uri.Scheme == Uri.UriSchemeHttps || (uri.Scheme == Uri.UriSchemeHttp && uri.IsLoopback))
            || uri.Query.Length > 0 || uri.Fragment.Length > 0)
        {
            throw new CliException($"'{url}' is not a registry's address. It must start with https://.");
        }

        return uri;
    }

    /// <summary>
    /// Fails unless a component from elsewhere is one the tool would write: only .cs and .nwui files, only in the
    /// component's own folder, and package names and versions that are nothing but that.
    /// </summary>
    public static void Validate(PublishedComponent c, string name, string source)
    {
        if (c is not { Title: not null, Namespace: not null, Files.Length: > 0, Dependencies.Nuget: not null, RegistryDependencies: not null })
        {
            Fail("it lacks a required property");
        }

        if (c.Name != name || !ComponentName().IsMatch(name) || c.Title.ToLowerInvariant() != name)
        {
            Fail($"its name is '{c.Name}' and its title '{c.Title}'");
        }

        if (!NamespaceName().IsMatch(c.Namespace))
        {
            Fail($"'{c.Namespace}' is not a namespace");
        }

        foreach (var file in c.Files)
        {
            if (file is not { Path: not null, Content: not null } || !SourcePath().IsMatch(file.Path) || !file.Path.StartsWith(c.Title + "/", StringComparison.Ordinal))
            {
                Fail($"it may not write '{file?.Path}'");
            }
        }

        foreach (var (id, version) in c.Dependencies.Nuget)
        {
            if (!PackageId().IsMatch(id) || version is null || !PackageRange().IsMatch(version))
            {
                Fail($"'{id} {version}' is not a package and its version");
            }
        }

        [DoesNotReturn]
        void Fail(string why) => throw new CliException($"{name} from {source} is not a component nwui can install: {why}.");
    }

    /// <summary>The part of the namespace that a registry's components get: <c>my-kit</c> gives <c>MyKit</c>.</summary>
    private static string NamespacePart(string registry) =>
        string.Concat(registry.Split('-').Where(p => p.Length > 0).Select(p => char.ToUpperInvariant(p[0]) + p[1..]));

    private Component FromKit(string name)
    {
        var item = kit.Find(name) ?? throw new CliException($"Unknown component: {name}. See them with: dotnet nwui list");
        return new(
            name,
            item.Manifest.Title,
            state.Namespace,
            [.. item.Files.Select(f => f with { Content = Rename(f.Content, kit.SourceNamespace, state.Namespace) })],
            item.Manifest.RegistryDependencies,
            item.Manifest.Dependencies.Nuget.ToDictionary(p => p, kit.PackageVersion),
            kit.NwUiRange,
            new("LICENSE.txt", kit.License!));
    }

    private Component Download(string name)
    {
        var slash = name.IndexOf('/');
        var (registry, component) = (name[1..slash], name[(slash + 1)..]);
        var url = new Uri(BaseUrl(registry), component + ".json");
        var c = Registry.ReadJson<PublishedComponent>(url.ToString(), Fetch(url));
        Validate(c, component, url.ToString());

        // Inside the namespace of the Kit's components, so they are in scope without a using.
        var ns = state.Namespace + "." + NamespacePart(registry);
        return new(
            name,
            $"@{registry}/{c.Title}",
            ns,
            [.. c.Files.Select(f => new RegistryFile($"@{registry}/{f.Path}", Rename(f.Content.Replace("\r\n", "\n"), c.Namespace, ns)))],
            [.. c.RegistryDependencies.Select(d => Resolve(d.StartsWith('@') ? OnlyTheKits(d) : $"@{registry}/{d}"))],
            c.Dependencies.Nuget,
            c.NwUi ?? kit.NwUiRange,
            c.License is null ? null : new($"@{registry}/LICENSE.txt", c.License));

        string OnlyTheKits(string dependency) => dependency.StartsWith(KitPrefix, StringComparison.Ordinal)
            ? dependency
            : throw new CliException($"{name} needs {dependency}, from a registry other than its own and the Kit's. That is not supported.");
    }

    /// <summary>Moves source from its registry's namespace, and the Kit's, to the app's. In one pass, as the app's may contain them.</summary>
    private string Rename(string source, string from, string to) =>
        Regex.Replace(source, $@"(?<![\w.])({Regex.Escape(from)}|{Regex.Escape(kit.SourceNamespace)})(?!\w)", m => m.Value == from ? to : state.Namespace);

    private Uri BaseUrl(string registry) => state.Registries?.TryGetValue(registry, out var url) == true
        ? ParseUrl(url)
        : throw new CliException($"This app has no registry called @{registry}. Add it with: dotnet nwui registry add {registry} <url>");

    private string Fetch(Uri url)
    {
        try
        {
            return fetch(url);
        }
        catch (Exception e) when (e is HttpRequestException or OperationCanceledException)
        {
            throw new CliException($"Could not get {url}: {e.Message}");
        }
    }

    [GeneratedRegex(@"^[a-z][a-z0-9]*\z")]
    private static partial Regex ComponentName();

    [GeneratedRegex(@"^[_\p{L}]\w*(\.[_\p{L}]\w*)*\z")]
    public static partial Regex NamespaceName();

    [GeneratedRegex(@"^\w+(/\w+)*(\.\w+)*\.(cs|nwui)\z", RegexOptions.ECMAScript)]
    private static partial Regex SourcePath();

    [GeneratedRegex(@"^\w+([.-]\w+)*\z", RegexOptions.ECMAScript)]
    private static partial Regex PackageId();

    [GeneratedRegex(@"^[\[(]?\d+(\.\d+)+[\w.-]*(, ?(\d+(\.\d+)+[\w.-]*)?)?[\])]?\z", RegexOptions.ECMAScript)]
    private static partial Regex PackageRange();
}