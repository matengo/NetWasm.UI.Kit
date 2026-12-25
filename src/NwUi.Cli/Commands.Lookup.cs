using System.Text.Encodings.Web;
using System.Text.Json;

namespace NwUi.Cli;

/// <summary>The commands that tell what there is, for people and, with --json, for programs.</summary>
internal sealed partial class Commands
{
    // Source is full of < and ', which the default encoder makes unreadable.
    private static readonly JsonSerializerOptions Readable = new(Registry.Json) { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    /// <summary>Finds components, whole-page examples and themes. Without words: all of them.</summary>
    public int Search(IReadOnlyList<string> words, bool json)
    {
        var results = Finder.Find(registry, words);
        if (json)
        {
            WriteJson(results);
            return 0;
        }

        if (results.Count == 0)
        {
            output.WriteLine($"Nothing about {string.Join(' ', words)}. See everything with: dotnet nwui search");
            return 0;
        }

        var width = results.Max(r => r.Name.Length);
        foreach (var result in results)
        {
            output.WriteLine($"{result.Name.PadRight(width)}  {result.Kind,-9}  {result.Description}");
        }

        output.WriteLine();
        output.WriteLine("Read more with: dotnet nwui view <name>");
        return 0;
    }

    /// <summary>Shows a component's examples and parameters, a whole-page example, or a theme.</summary>
    public int View(string? projectPath, string name, bool json, bool source)
    {
        if (FullExample.All.FirstOrDefault(e => string.Equals(e.Name, name, StringComparison.OrdinalIgnoreCase)) is { } example)
        {
            if (json)
            {
                WriteJson(example);
            }
            else
            {
                output.Write(example.Markdown());
            }

            return 0;
        }

        if (ThemeGallery.All.FirstOrDefault(t => string.Equals(t.Theme.Code, name, StringComparison.OrdinalIgnoreCase)) is { } theme)
        {
            if (json)
            {
                WriteJson(new { theme.Theme.Name, theme.Title, theme.Author, theme.Description, Css = theme.Theme.Css() });
            }
            else
            {
                output.Write($"# {theme.Title}\n\n{theme.Description} By {theme.Author}.\n\n```sh\ndotnet nwui apply {theme.Theme.Code}\n```\n\n```css\n{theme.Theme.Css().TrimEnd()}\n```\n");
            }

            return 0;
        }

        ComponentDoc doc;
        IReadOnlyList<RegistryFile> files;
        if (name.StartsWith('@') && !name.StartsWith("@nwui/", StringComparison.OrdinalIgnoreCase))
        {
            var catalog = new Catalog(registry, Installed(AppProject.Open(projectPath)), host.Fetch);
            var component = catalog.Get(catalog.Resolve(name));
            (doc, files) = (ComponentDoc.Of(component), component.Files);
        }
        else
        {
            var item = registry.Find(name.StartsWith('@') ? name["@nwui/".Length..] : name)
                ?? throw new CliException($"There is no component, example or theme called {name}. Look for one with: dotnet nwui search <words>");
            (doc, files) = (ComponentDoc.Of(item), item.Files);
        }

        if (json)
        {
            WriteJson(new { doc.Name, doc.Title, doc.Description, doc.Command, doc.Uses, doc.Packages, doc.Examples, doc.Parts, Files = source ? files : null });
            return 0;
        }

        output.Write(doc.Markdown());
        if (source)
        {
            output.Write("\n## Source\n");
            foreach (var file in files)
            {
                output.Write($"\n### {file.Path}\n\n```{(file.Path.EndsWith(".cs", StringComparison.Ordinal) ? "csharp" : "razor")}\n{file.Content.TrimEnd()}\n```\n");
            }
        }

        return 0;
    }

    /// <summary>Shows how the Kit is set up in the app.</summary>
    public int Info(string? projectPath, bool json)
    {
        var project = AppProject.Open(projectPath);
        var state = KitState.Load(project.Directory);
        List<string> components = state is null ? [] : [.. InstalledComponents(project.Directory, state).Keys.Order(StringComparer.Ordinal)];
        if (json)
        {
            WriteJson(new
            {
                Project = Path.GetFileName(project.FilePath),
                Ready = state is not null,
                state?.Namespace,
                state?.Directory,
                state?.Theme,
                KitVersion = state?.Version,
                ToolVersion = registry.Version,
                Components = components,
                state?.Registries,
            });
            return 0;
        }

        output.WriteLine($"Project     {Path.GetFileName(project.FilePath)}");
        if (state is null)
        {
            output.WriteLine("The Kit is not set up here. Do it with: dotnet nwui init");
            return 0;
        }

        output.WriteLine($"Namespace   {state.Namespace}");
        output.WriteLine($"Directory   {state.Directory}");
        output.WriteLine($"Theme       {state.Theme ?? "neutral"}");
        output.WriteLine($"Kit         {state.Version}{(state.Version == registry.Version ? "" : $" (this tool has {registry.Version}; see: dotnet nwui diff)")}");
        output.WriteLine($"Components  {(components.Count == 0 ? "none" : string.Join(", ", components))}");
        foreach (var (name, url) in state.Registries ?? [])
        {
            output.WriteLine($"Registry    @{name} {url}");
        }

        return 0;
    }

    private void WriteJson<T>(T value) => output.WriteLine(JsonSerializer.Serialize(value, Readable));
}
