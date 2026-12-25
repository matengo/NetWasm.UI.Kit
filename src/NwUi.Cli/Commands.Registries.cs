using System.Text.RegularExpressions;

namespace NwUi.Cli;

/// <summary>The commands for third-party registries.</summary>
internal sealed partial class Commands
{
    /// <summary>Lets the app add components from a registry. The address goes in nwui.json, where reviewers see it.</summary>
    public int RegistryAdd(string? projectPath, string name, string url)
    {
        name = name.TrimStart('@');

        // Its components get a namespace with this name, so a component's name would clash with the type.
        if (!RegistryName().IsMatch(name) || name == "nwui" || registry.Find(name) is not null)
        {
            throw new CliException($"'{name}' cannot be a registry's name. Use lower-case letters, digits and dashes, and not nwui or the name of a component.");
        }

        var project = AppProject.Open(projectPath);
        var state = Installed(project);
        var address = Catalog.ParseUrl(url).ToString();
        if (state.Registries?.GetValueOrDefault(name) is { } existing && existing != address && InstalledFrom(state, name).Count > 0)
        {
            throw new CliException($"The app has components from @{name} at {existing}. Remove them first, or give this registry another name.");
        }

        (state.Registries ??= new(StringComparer.Ordinal))[name] = address;
        var count = new Catalog(registry, state, host.Fetch).Index(name).Items.Length;
        state.Save(project.Directory);

        output.WriteLine($"  added    @{name} ({address}) to {KitState.FileName}");
        output.WriteLine();
        output.WriteLine($"It has {count} component{(count == 1 ? "" : "s")}. See them with: dotnet nwui list @{name}");
        output.WriteLine("Their source, and the packages they need, become part of your app. Review them as you would any dependency.");
        return 0;
    }

    public int RegistryRemove(string? projectPath, string name)
    {
        name = name.TrimStart('@');
        var project = AppProject.Open(projectPath);
        var state = Installed(project);
        if (state.Registries?.ContainsKey(name) != true)
        {
            throw new CliException($"This app has no registry called @{name}.");
        }

        var installed = InstalledFrom(state, name);
        if (installed.Count > 0)
        {
            throw new CliException($"The app has components from @{name}. First: dotnet nwui remove {string.Join(' ', installed)}");
        }

        state.Registries.Remove(name);
        state.Registries = state.Registries.Count > 0 ? state.Registries : null;
        state.Save(project.Directory);
        output.WriteLine($"  removed  @{name} from {KitState.FileName}");
        return 0;
    }

    public int RegistryList(string? projectPath)
    {
        var state = Installed(AppProject.Open(projectPath));
        output.WriteLine("@nwui (built in)");
        foreach (var (name, url) in state.Registries ?? [])
        {
            output.WriteLine($"@{name} {url}");
        }

        return 0;
    }

    /// <summary>Turns a folder of components into the JSON that <c>add</c> reads.</summary>
    public int RegistryBuild(string source, string destination)
    {
        var built = Registry.FromFolder(source);
        built.WriteJson(destination);
        output.WriteLine($"  created  {destination} with {string.Join(", ", built.Items.Select(i => i.Manifest.Name))}");
        output.WriteLine();
        output.WriteLine("Put the folder on any web server. Apps then use it with: dotnet nwui registry add <name> <url>");
        return 0;
    }

    private static List<string> InstalledFrom(KitState state, string name) =>
        [.. (state.Components ?? []).Keys.Where(c => c.StartsWith($"@{name}/", StringComparison.Ordinal))];

    [GeneratedRegex(@"^[a-z][a-z0-9]*(-[a-z0-9]+)*\z")]
    private static partial Regex RegistryName();
}
