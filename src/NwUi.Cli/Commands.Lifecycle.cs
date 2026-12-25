using System.Text.RegularExpressions;

namespace NwUi.Cli;

/// <summary>The commands for what comes before and after adding components: new apps, themes, updates and removal.</summary>
internal sealed partial class Commands
{
    /// <summary>Writes a theme to styles/theme.css, on top of kit.css.</summary>
    public int Apply(string? projectPath, string code, bool overwrite)
    {
        var theme = ThemeGallery.Find(code, Environment.CurrentDirectory);
        var project = AppProject.Open(projectPath);
        var state = Installed(project);

        // The theme sets the variables of this version's kit.css.
        var kitCss = state.Write(project.Directory, KitCss, registry.KitCss, overwrite: false);
        if (kitCss is WriteResult.Created or WriteResult.Updated)
        {
            Report(kitCss, KitCss);
        }

        var result = state.Write(project.Directory, ThemeCss, theme.Css(), overwrite);
        Report(result, ThemeCss);
        if (result == WriteResult.Kept)
        {
            state.Save(project.Directory);
            return KeptMessage();
        }

        AddStylesheet(project);
        var input = Path.Combine(project.Directory, "styles", "app.css");
        var css = File.ReadAllText(input);
        if (!Regex.IsMatch(css, @"@import\s+[""'](\./)?theme\.css[""']"))
        {
            File.WriteAllText(input, InsertAfter(css, @"@import\s+[""'](\./)?kit\.css[""']", "@import \"./theme.css\";\n"));
            Report(WriteResult.Updated, "styles/app.css");
        }

        // init and diff read a theme of your own again, from the project.
        state.Theme = code.EndsWith(".json", StringComparison.OrdinalIgnoreCase)
            ? Path.GetRelativePath(project.Directory, Path.GetFullPath(code)).Replace('\\', '/')
            : theme.Code;
        state.Save(project.Directory);

        if (kitCss == WriteResult.Kept && !File.ReadAllText(Path.Combine(project.Directory, KitCss)).Contains("--elevation-xs", StringComparison.Ordinal))
        {
            output.WriteLine($"  note     {KitCss} has your changes and is from before themes could set shadows. See what is new with: dotnet nwui diff kit.css");
        }

        output.WriteLine();
        output.WriteLine($"The theme is {theme.Code}.");
        return 0;
    }

    /// <summary>Lists the ready-made themes.</summary>
    public int Themes()
    {
        var width = ThemeGallery.All.Max(t => t.Theme.Code.Length);
        foreach (var theme in ThemeGallery.All)
        {
            output.WriteLine($"{theme.Theme.Code.PadRight(width)}  {theme.Description}");
        }

        output.WriteLine();
        output.WriteLine("Use one with: dotnet nwui apply <theme>. Or put your own together at https://matengo.github.io/NetWasm.UI.Kit/themes");
        return 0;
    }

    /// <summary>
    /// Without names: which files are not as this version of the tool has them, and why. With names: the change
    /// that taking this version's files would make, as a unified diff.
    /// </summary>
    public int Diff(string? projectPath, IReadOnlyList<string> names)
    {
        var project = AppProject.Open(projectPath);
        var state = Installed(project);
        var catalog = new Catalog(registry, state, host.Fetch);
        var installed = InstalledComponents(project.Directory, state);
        if (names.Count > 0)
        {
            // Mistakes and failed downloads come out before any output.
            var differences = names.SelectMany(Compare).ToList();
            foreach (var (file, current, latest) in differences)
            {
                output.WriteLine($"--- {(current is null ? "/dev/null" : "a/" + file)}");
                output.WriteLine($"+++ {(latest is null ? "/dev/null" : "b/" + file)}");
                output.Write(LineDiff.Unified(current ?? "", latest ?? ""));
            }

            if (differences.Count == 0)
            {
                output.WriteLine("No differences.");
            }

            return 0;
        }

        var changes = Compare("kit.css").Concat(state.Theme is null ? [] : Compare("theme.css")).ToList();
        foreach (var name in installed.Keys)
        {
            try
            {
                changes.AddRange(Compare(name));
            }
            catch (CliException e) when (name[0] == '@')
            {
                output.WriteLine($"  note     {name} was not compared. {e.Message}");
            }
        }

        foreach (var (file, current, latest) in changes)
        {
            var yours = current is not null && !state.IsUntouched(project.Directory, file);
            var newer = latest is not null && !state.Wrote(file, latest);
            output.WriteLine((current, latest) switch
            {
                (null, _) when state.Files.ContainsKey(file) => $"  deleted  {file} (by you)",
                (null, _) => $"  new      {file} (this version adds it)",
                (_, null) => $"  gone     {file} (this version no longer has it)",
                _ when yours && newer => $"  changed  {file} (by you, and by this version)",
                _ when yours => $"  changed  {file} (by you)",
                _ => $"  update   {file} (this version has another one)",
            });
        }

        if (changes.Count == 0)
        {
            output.WriteLine("Everything is as this version of nwui has it.");
            return 0;
        }

        output.WriteLine();
        output.WriteLine("See the changes with: dotnet nwui diff <component>");
        output.WriteLine("Take this version's with: dotnet nwui add <component>, or init for kit.css");
        return 0;

        // The files of a component, or the stylesheet, that differ. Null is for a file that is not there.
        List<(string File, string? Current, string? Latest)> Compare(string name)
        {
            List<(string File, string? Latest)> files;
            if (name is "kit.css" or KitCss)
            {
                files = [(KitCss, registry.KitCss)];
            }
            else if (name is "theme.css" or ThemeCss)
            {
                var code = state.Theme ?? throw new CliException("The app has no theme. Choose one with: dotnet nwui apply <theme>");
                files = [(ThemeCss, ThemeGallery.Find(code, project.Directory).Css())];
            }
            else
            {
                name = catalog.Resolve(name);
                if (!installed.TryGetValue(name, out var folder))
                {
                    throw new CliException($"{name} is not installed. Add it with: dotnet nwui add {name}");
                }

                files = [.. catalog.Get(name).Files.Select(f => ($"{state.Directory}/{f.Path}", (string?)f.Content))];
                files.AddRange([.. FilesIn(state, folder)
                    .Where(f => files.All(l => l.File != f) && File.Exists(Path.Combine(project.Directory, f)))
                    .Select(f => (f, (string?)null))]);
            }

            return [.. files.Select(f => (f.File, Current: Read(f.File), f.Latest)).Where(f => f.Current != f.Latest)];
        }

        string? Read(string file)
        {
            var path = Path.Combine(project.Directory, file);
            return File.Exists(path) ? File.ReadAllText(path).Replace("\r\n", "\n") : null;
        }
    }

    /// <summary>Deletes components, except files with changes (unless forced). Works offline.</summary>
    public int Remove(string? projectPath, IReadOnlyList<string> names, bool force)
    {
        if (names.Count == 0)
        {
            throw new CliException("Which components? For example: dotnet nwui remove tooltip");
        }

        var project = AppProject.Open(projectPath);
        var state = Installed(project);
        var catalog = new Catalog(registry, state, host.Fetch);
        var installed = InstalledComponents(project.Directory, state);
        var removed = names.Select(catalog.Resolve).Distinct().ToList();
        if (removed.Find(n => !installed.ContainsKey(n)) is { } missing)
        {
            throw new CliException($"{missing} is not installed.");
        }

        var remaining = installed.Keys.Except(removed).ToList();
        foreach (var name in removed)
        {
            var users = remaining.Where(r => DependenciesOf(r).Contains(name)).ToList();
            if (users.Count > 0)
            {
                throw new CliException($"{name} is used by {string.Join(", ", users)}. Remove that too, or keep both.");
            }
        }

        var kept = false;
        foreach (var name in removed)
        {
            output.WriteLine(name);
            var keptHere = false;
            foreach (var file in FilesIn(state, installed[name]))
            {
                var path = Path.Combine(project.Directory, file);
                if (File.Exists(path))
                {
                    if (!force && !state.IsUntouched(project.Directory, file))
                    {
                        Report(WriteResult.Kept, file);
                        keptHere = true;
                        continue;
                    }

                    File.Delete(path);
                    output.WriteLine($"  deleted  {file}");
                }

                state.Files.Remove(file);
            }

            DeleteEmpty(Path.Combine(project.Directory, state.Directory, installed[name]));
            if (!keptHere)
            {
                state.Components?.Remove(name);
            }

            kept |= keptHere;
        }

        state.Components = state.Components is { Count: > 0 } ? state.Components : null;
        state.Save(project.Directory);

        // Whether the app itself uses these is not for the tool to say.
        var used = remaining.SelectMany(DependenciesOf).ToHashSet();
        var unused = removed.SelectMany(DependenciesOf).Distinct().Where(d => remaining.Contains(d) && !used.Contains(d)).ToList();
        if (unused.Count > 0)
        {
            output.WriteLine();
            output.WriteLine($"No other component uses {string.Join(", ", unused)}. If your app does not either: dotnet nwui remove {string.Join(' ', unused)}");
        }

        var packages = removed.SelectMany(PackagesOf).Except(remaining.SelectMany(PackagesOf)).Where(p => p != "NwUi" && project.References(p)).ToList();
        if (packages.Count > 0)
        {
            output.WriteLine();
            output.WriteLine($"No other component uses the package {string.Join(", ", packages)}. If your app does not either: dotnet remove package <name>");
        }

        if (kept)
        {
            output.WriteLine("Files with your changes were kept. To delete them too, commit first and run again with --force.");
        }

        return kept ? 1 : 0;

        // Third-party ones are as recorded when they were added.
        IEnumerable<string> DependenciesOf(string name) => name[0] == '@'
            ? state.Components?.GetValueOrDefault(name) ?? []
            : registry.Find(name)!.Manifest.RegistryDependencies;

        IEnumerable<string> PackagesOf(string name) => name[0] == '@' ? [] : registry.Find(name)!.Manifest.Dependencies.Nuget;

        static void DeleteEmpty(string folder)
        {
            if (Directory.Exists(folder))
            {
                foreach (var child in Directory.GetDirectories(folder))
                {
                    DeleteEmpty(child);
                }

                if (!Directory.EnumerateFileSystemEntries(folder).Any())
                {
                    Directory.Delete(folder);
                }
            }
        }
    }

    /// <summary>Creates an app from NwUi's template and sets the Kit up in it.</summary>
    public int New(string folder, IReadOnlyList<string> names, bool all, string? theme)
    {
        // Mistakes come out before there is an app.
        if (theme is not null)
        {
            ThemeGallery.Find(theme, Environment.CurrentDirectory);
        }

        var catalog = new Catalog(registry, new KitState(), host.Fetch);
        foreach (var name in names)
        {
            catalog.Resolve(name);
        }

        if (!AppName().IsMatch(Path.GetFileName(Path.TrimEndingDirectorySeparator(folder))))
        {
            throw new CliException($"'{folder}' does not end in a name for an app. Use letters, digits, dots, dashes and underscores.");
        }

        if (File.Exists(folder) || (Directory.Exists(folder) && Directory.EnumerateFileSystemEntries(folder).Any()))
        {
            throw new CliException($"{folder} is there already and is not empty.");
        }

        if (host.Dotnet(["new", "install", $"NwUi.Templates@{registry.NwUiToolsVersion}", "--force"]) != 0
            || host.Dotnet(["new", "netwasm-ui", "-o", folder]) != 0)
        {
            throw new CliException("dotnet new failed. See above.");
        }

        output.WriteLine();
        Init(folder, ns: null, directory: null, overwrite: false);
        if (theme is not null)
        {
            output.WriteLine();
            Apply(folder, theme, overwrite: false);
        }

        if (all || names.Count > 0)
        {
            output.WriteLine();
            Add(folder, names, all, overwrite: false);
        }

        // This may run from a tool the app does not know, through dnx or installed elsewhere.
        output.WriteLine();
        var manifest = Path.Combine(folder, ".config", "dotnet-tools.json");
        if (host.Dotnet(["tool", "install", "NwUi.Cli", "--version", registry.Version, "--tool-manifest", manifest]) != 0)
        {
            output.WriteLine("Could not add nwui to the app. Do it there with: dotnet tool install NwUi.Cli");
        }

        output.WriteLine();
        output.WriteLine($"Your app is in {folder}. Start it there with: dotnet run");
        return 0;
    }

    [GeneratedRegex(@"^[\p{L}_][\w.-]*\z")]
    private static partial Regex AppName();
}
