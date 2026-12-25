using System.Text.RegularExpressions;

namespace NwUi.Cli;

/// <summary>What the commands do, apart from parsing their arguments. Each returns the exit code.</summary>
internal sealed class Commands(Registry registry, TextWriter output)
{
    private const string KitCss = "styles/kit.css";

    public int Init(string? projectPath, string? ns, string? directory, bool overwrite)
    {
        var project = AppProject.Open(projectPath);
        project.CheckNwUi(registry.NwUiRange);

        var state = KitState.Load(project.Directory) ?? new KitState();
        directory = directory is null ? null : Normalize(directory);
        if (state.Files.Keys.Any(f => f != KitCss) && ((ns ?? state.Namespace) != state.Namespace || (directory ?? state.Directory) != state.Directory))
        {
            throw new CliException($"Components are already installed in {state.Directory} ({state.Namespace}). Move them first, then edit {KitState.FileName}.");
        }

        // Not the app's own namespace: there, types such as Button and Label would hide the Html methods.
        state.Namespace = ns ?? (state.Namespace.Length > 0 ? state.Namespace : project.RootNamespace + ".Components.UI");
        state.Directory = directory ?? (state.Directory.Length > 0 ? state.Directory : "Components/UI");
        if (!Regex.IsMatch(state.Namespace, @"^[_\p{L}]\w*(\.[_\p{L}]\w*)*$"))
        {
            throw new CliException($"'{state.Namespace}' is not a namespace. Pass --namespace <name>.");
        }

        AddStylesheet(project);
        var kitCss = state.Write(project.Directory, KitCss, registry.KitCss, overwrite);
        Report(kitCss, KitCss);

        if (!project.ReferencesTailwind)
        {
            project.AddPackage("NwUi.Tailwind", registry.Version, privateAssets: true);
            output.WriteLine($"  added    NwUi.Tailwind {registry.Version} to {Path.GetFileName(project.FilePath)}");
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

        var unknown = names.Where(n => registry.Find(n) is null).ToList();
        if (unknown.Count > 0)
        {
            throw new CliException($"Unknown component: {string.Join(", ", unknown)}. See them with: dotnet nwui list");
        }

        var project = AppProject.Open(projectPath);
        project.CheckNwUi(registry.NwUiRange);
        var state = KitState.Load(project.Directory) ?? throw new CliException("Run this first: dotnet nwui init");

        var requested = all ? registry.Items.ToList() : [.. names.Select(n => registry.Find(n)!).Distinct()];
        var items = registry.WithDependencies(requested);
        var kept = false;
        foreach (var item in items)
        {
            var isRequested = requested.Contains(item);
            output.WriteLine(isRequested ? item.Manifest.Name : $"{item.Manifest.Name} (dependency)");
            foreach (var file in item.Files)
            {
                // --overwrite is about the components asked for, not the ones that come along.
                var path = $"{state.Directory}/{file.Path}";
                var result = state.Write(project.Directory, path, Registry.WithNamespace(file.Content, state.Namespace), overwrite && isRequested);
                Report(result, path);
                kept |= isRequested && result == WriteResult.Kept;
            }
        }

        state.Write(project.Directory, $"{state.Directory}/LICENSE.txt", registry.License, overwrite: false);

        foreach (var package in items.SelectMany(i => i.Manifest.Dependencies.Nuget).Distinct().Where(p => p != "NwUi"))
        {
            // NwUi's packages share the app's NwUi version. The Kit's own follow the Kit.
            var range = registry.PackageVersion(package);
            var version = range == registry.NwUiRange && project.NwUiVersion is { } used ? used : Regex.Match(range, @"\d+(\.\d+)+[\w.-]*").Value;
            if (project.AddPackage(package, version))
            {
                output.WriteLine($"  added    {package} {version} to {Path.GetFileName(project.FilePath)}");
            }
        }

        state.Version = registry.Version;
        state.Save(project.Directory);

        output.WriteLine();
        output.WriteLine($"Use them with @using {state.Namespace} in a .nwui file, or using {state.Namespace}; in C#.");
        return kept ? KeptMessage() : 0;
    }

    /// <summary>Lists the components. Works anywhere; in an app it also shows which ones it has.</summary>
    public int List(string? projectPath)
    {
        KitState? state = null;
        var directory = "";
        if (projectPath is not null || Directory.GetFiles(".", "*.csproj").Length == 1)
        {
            directory = AppProject.Open(projectPath).Directory;
            state = KitState.Load(directory);
        }

        var width = registry.Items.Max(i => i.Manifest.Name.Length);
        foreach (var item in registry.Items)
        {
            var files = item.Files.Select(f => $"{state?.Directory}/{f.Path}")
                .Where(f => state is not null && state.Files.ContainsKey(f) && File.Exists(Path.Combine(directory, f)))
                .ToList();
            var status = files.Count == 0 ? "" : files.All(f => state!.IsUntouched(directory, f)) ? " [installed]" : " [installed, modified]";
            output.WriteLine($"{item.Manifest.Name.PadRight(width)}  {item.Manifest.Description}{status}");
        }

        return 0;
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

    private static string AfterTailwind(string css, string import)
    {
        var tailwind = Regex.Match(css, @"@import\s+[""']tailwindcss[""'][^;]*;[ \t]*(\r?\n)?");
        return css.Insert(tailwind.Index + tailwind.Length, (tailwind.Value.EndsWith('\n') ? "" : "\n") + import);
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
