using System.Text.RegularExpressions;

namespace NwUi.Cli;

/// <summary>What the commands do, apart from parsing their arguments. Each returns the exit code.</summary>
internal sealed partial class Commands(Registry registry, Host host, TextWriter output)
{
    private const string KitCss = "styles/kit.css";
    private const string ThemeCss = "styles/theme.css";

    public int Init(string? projectPath, string? ns, string? directory, bool overwrite, bool agents = true)
    {
        var project = AppProject.Open(projectPath);
        project.CheckNwUi(registry.NwUiRange);

        var state = KitState.Load(project.Directory) ?? new KitState();
        directory = directory is null ? null : Normalize(directory);
        if (state.Files.Keys.Any(f => f is not (KitCss or ThemeCss)) && ((ns ?? state.Namespace) != state.Namespace || (directory ?? state.Directory) != state.Directory))
        {
            throw new CliException($"Components are already installed in {state.Directory} ({state.Namespace}). Move them first, then edit {KitState.FileName}.");
        }

        // Not the app's own namespace: there, types such as Button and Label would hide the Html methods.
        state.Namespace = ns ?? (state.Namespace.Length > 0 ? state.Namespace : project.RootNamespace + ".Components.UI");
        state.Directory = directory ?? (state.Directory.Length > 0 ? state.Directory : "Components/UI");
        if (!Catalog.NamespaceName().IsMatch(state.Namespace))
        {
            throw new CliException($"'{state.Namespace}' is not a namespace. Pass --namespace <name>.");
        }

        AddStylesheet(project);
        var kitCss = state.Write(project.Directory, KitCss, registry.KitCss, overwrite);
        Report(kitCss, KitCss);
        if (state.Theme is not null)
        {
            Report(state.Write(project.Directory, ThemeCss, ThemeGallery.Find(state.Theme, project.Directory).Css(), overwrite: false), ThemeCss);
        }

        if (!project.ReferencesTailwind)
        {
            project.AddPackage("NwUi.Tailwind", registry.Version, privateAssets: true);
            output.WriteLine($"  added    NwUi.Tailwind {registry.Version} to {Path.GetFileName(project.FilePath)}");
        }

        if (agents)
        {
            AddAgentInstructions(project, state);
        }

        state.Version = registry.Version;
        state.Save(project.Directory);

        output.WriteLine();
        output.WriteLine("Ready. Add a component with: dotnet nwui add button");
        return kitCss == WriteResult.Kept ? KeptMessage() : 0;
    }

    public int Add(string? projectPath, IReadOnlyList<string> names, bool all, bool overwrite)
    {
        if (names.Count == 0 && !all)
        {
            throw new CliException("Which components? For example: dotnet nwui add button dialog. See them with: dotnet nwui list");
        }

        var project = AppProject.Open(projectPath);
        project.CheckNwUi(registry.NwUiRange);
        var state = Installed(project);
        var catalog = new Catalog(registry, state, host.Fetch);

        // Everything is found, and downloaded, before anything is written.
        var requested = names.Select(catalog.Resolve).Concat(all ? registry.Items.Select(i => i.Manifest.Name) : []).Distinct().ToList();
        var components = catalog.WithDependencies(requested);
        foreach (var component in components.Where(c => c.IsThirdParty))
        {
            project.CheckNwUi(component.NwUiRange, component.Name);
        }

        var kept = false;
        foreach (var component in components)
        {
            var isRequested = requested.Contains(component.Name);
            output.WriteLine(isRequested ? component.Name : $"{component.Name} (dependency)");
            foreach (var file in component.Files)
            {
                // --overwrite is about the components asked for, not the ones that come along.
                var path = $"{state.Directory}/{file.Path}";
                var result = state.Write(project.Directory, path, file.Content, overwrite && isRequested);
                Report(result, path);
                kept |= isRequested && result == WriteResult.Kept;
            }

            if (component.License is { } license)
            {
                state.Write(project.Directory, $"{state.Directory}/{license.Path}", license.Content, overwrite: false);
            }

            if (component.IsThirdParty)
            {
                (state.Components ??= new(StringComparer.Ordinal))[component.Name] = [.. component.Dependencies];
            }
        }

        foreach (var (package, given) in components.SelectMany(c => c.Packages).DistinctBy(p => p.Key).Where(p => p.Key != "NwUi"))
        {
            // NwUi's packages share the app's NwUi version. The Kit's own follow the Kit, and others are as their registry says.
            var range = registry.Uses(package) ? registry.PackageVersion(package) : given;
            var version = range == registry.NwUiRange && project.NwUiVersion is { } used ? used : Regex.Match(range, @"\d+(\.\d+)+[\w.-]*").Value;
            if (project.AddPackage(package, version))
            {
                output.WriteLine($"  added    {package} {version} to {Path.GetFileName(project.FilePath)}");
            }
        }

        state.Version = registry.Version;
        state.Save(project.Directory);

        output.WriteLine();
        foreach (var ns in components.Where(c => requested.Contains(c.Name)).Select(c => c.Namespace).Distinct())
        {
            output.WriteLine($"Use them with @using {ns} in a .nwui file, or using {ns}; in C#.");
        }

        return kept ? KeptMessage() : 0;
    }

    /// <summary>Lists the Kit's components, which works anywhere, or another registry's. In an app it also shows which ones it has.</summary>
    public int List(string? projectPath, string? from)
    {
        if (from is not null)
        {
            var app = AppProject.Open(projectPath);
            var known = Installed(app);
            from = from.TrimStart('@');
            Write(new Catalog(registry, known, host.Fetch).Index(from).Items.Select(i => ($"@{from}/{i.Name}", i.Description, $"@{from}/{i.Title}")), app.Directory, known);
            return 0;
        }

        KitState? state = null;
        var directory = "";
        if (projectPath is not null || Directory.GetFiles(".", "*.csproj").Length == 1)
        {
            directory = AppProject.Open(projectPath).Directory;
            state = KitState.Load(directory);
        }

        Write(registry.Items.Select(i => (i.Manifest.Name, i.Manifest.Description, i.Manifest.Title)), directory, state);
        return 0;

        void Write(IEnumerable<(string Name, string Description, string Folder)> components, string directory, KitState? state)
        {
            var rows = components.ToList();
            var width = rows.Select(r => r.Name.Length).DefaultIfEmpty().Max();
            foreach (var (name, description, folder) in rows)
            {
                var files = state is null ? [] : FilesIn(state, folder).Where(f => File.Exists(Path.Combine(directory, f))).ToList();
                var status = files.Count == 0 ? "" : files.All(f => state!.IsUntouched(directory, f)) ? " [installed]" : " [installed, modified]";
                output.WriteLine($"{name.PadRight(width)}  {description}{status}");
            }
        }
    }

    private static KitState Installed(AppProject project) =>
        KitState.Load(project.Directory) ?? throw new CliException("Run this first: dotnet nwui init");

    /// <summary>The files the tool has written in a component's folder.</summary>
    private static List<string> FilesIn(KitState state, string folder) =>
        [.. state.Files.Keys.Where(f => f.StartsWith($"{state.Directory}/{folder}/", StringComparison.Ordinal))];

    /// <summary>The components the app has, by name, with their folders. One whose files are all gone is not there.</summary>
    private Dictionary<string, string> InstalledComponents(string directory, KitState state)
    {
        // A third-party component's folder has capitals that its name does not tell.
        var thirdParty = (state.Components ?? []).Keys.Select(name => (Name: name, Folder: state.Files.Keys
            .Where(f => f.StartsWith($"{state.Directory}/{name}/", StringComparison.OrdinalIgnoreCase))
            .Select(f => f.Substring(state.Directory.Length + 1, name.Length))
            .FirstOrDefault(name)));
        return registry.Items.Select(i => (i.Manifest.Name, Folder: i.Manifest.Title))
            .Concat(thirdParty)
            .Where(c => FilesIn(state, c.Folder).Any(f => File.Exists(Path.Combine(directory, f))))
            .ToDictionary(c => c.Name, c => c.Folder);
    }

    /// <summary>
    /// Makes styles/app.css import Tailwind and the Kit's tokens, and index.html link the result.
    /// </summary>
    private void AddStylesheet(AppProject project)
    {
        var input = Path.Combine(project.Directory, "styles", "app.css");
        var existing = Path.Combine(project.Directory, "wwwroot", "app.css");
        var moved = Path.Combine(project.Directory, "styles", "site.css");
        var move = File.Exists(existing);
        if (move && File.Exists(moved))
        {
            throw new CliException("Tailwind generates app.css, but the app has a wwwroot/app.css, and styles/site.css, where it would be moved, is taken. Move or merge one of them first.");
        }

        Directory.CreateDirectory(Path.GetDirectoryName(input)!);
        if (move)
        {
            // Tailwind's output takes the name. In the base layer the app's own rules, such as one for every
            // button, give way to the components' classes.
            File.Move(existing, moved);
            output.WriteLine("  moved    wwwroot/app.css to styles/site.css, imported by styles/app.css");
        }

        var css = File.Exists(input) ? File.ReadAllText(input) : "";
        var result = css;
        if (!Regex.IsMatch(result, @"@import\s+[""']tailwindcss[""']"))
        {
            result = "@import \"tailwindcss\";\n" + result;
        }

        if (!Regex.IsMatch(result, @"@import\s+[""'](\./)?kit\.css[""']"))
        {
            result = AfterTailwind(result, "@import \"./kit.css\";\n");
        }

        if (move)
        {
            result = AfterTailwind(result, "@import \"./site.css\" layer(base);\n");
        }

        if (result != css)
        {
            File.WriteAllText(input, result);
            Report(css.Length == 0 ? WriteResult.Created : WriteResult.Updated, "styles/app.css");
        }

        LinkStylesheet(project);
    }

    private static string AfterTailwind(string css, string import) => InsertAfter(css, @"@import\s+[""']tailwindcss[""']", import);

    /// <summary>Inserts a line after the at-rule that starts like the pattern.</summary>
    private static string InsertAfter(string css, string rule, string line)
    {
        var match = Regex.Match(css, rule + @"[^;]*;[ \t]*(\r?\n)?");
        return css.Insert(match.Index + match.Length, (match.Value.EndsWith('\n') ? "" : "\n") + line);
    }

    private void LinkStylesheet(AppProject project)
    {
        var index = Path.Combine(project.Directory, "wwwroot", "index.html");
        var html = File.Exists(index) ? File.ReadAllText(index) : "";
        if (Regex.IsMatch(html, @"href\s*=\s*[""'][^""']*\bapp\.css"))
        {
            return;
        }

        var head = html.IndexOf("</head>", StringComparison.OrdinalIgnoreCase);
        if (head < 0)
        {
            output.WriteLine("  note     link the stylesheet from your page: <link rel=\"stylesheet\" href=\"/app.css\" />");
            return;
        }

        var href = html.Contains("<base ", StringComparison.OrdinalIgnoreCase) ? "app.css" : "/app.css";
        File.WriteAllText(index, html.Insert(head, $"  <link rel=\"stylesheet\" href=\"{href}\" />\n"));
        Report(WriteResult.Updated, "wwwroot/index.html");
    }

    /// <summary>Tells AI coding agents about the Kit. The file is the app's own, so it is not in nwui.json.</summary>
    private void AddAgentInstructions(AppProject project, KitState state)
    {
        var path = Path.Combine(project.Directory, AgentInstructions.FileName);
        var before = File.Exists(path) ? File.ReadAllText(path) : null;
        var after = AgentInstructions.Update(before, state);
        if (after != before)
        {
            File.WriteAllText(path, after);
            Report(before is null ? WriteResult.Created : WriteResult.Updated, AgentInstructions.FileName);
        }
    }

    private void Report(WriteResult result, string file) => output.WriteLine(result switch
    {
        WriteResult.Created => $"  created  {file}",
        WriteResult.Updated => $"  updated  {file}",
        WriteResult.Kept => $"  kept     {file} (it has your changes)",
        _ => $"  same     {file}",
    });

    private int KeptMessage()
    {
        output.WriteLine("Files with your changes were kept. To replace them, commit first and run again with --overwrite.");
        return 1;
    }

    private static string Normalize(string directory)
    {
        var result = directory.Replace('\\', '/').TrimEnd('/');
        result = result.StartsWith("./", StringComparison.Ordinal) ? result[2..] : result;
        return result.Length == 0 || Path.IsPathRooted(result) || result.Split('/').Contains("..")
            ? throw new CliException("--dir must be a folder in the project, such as Components/UI.")
            : result;
    }
}
