namespace NwUi.Cli;

internal static class CommandLine
{
    private const string Help = """
        Adds NetWasm.UI Kit components to your app as source you own.

        Usage: dotnet nwui <command> [options]

          init                 Set up Tailwind CSS, the design tokens and nwui.json
            --namespace <name>   The components' namespace (default: <app>.Components.UI)
            --dir <folder>       The components' folder (default: Components/UI)
            --overwrite          Replace styles/kit.css even if you changed it
            --no-agents          Do not write about the Kit in AGENTS.md, for AI agents

          search [words]       Find components, whole-page examples and themes, such as: search modal
            --json               For programs

          view <name>          Show a component's examples and parameters, a whole-page example or a theme
            --source             And the component's source
            --json               For programs

          add <component...>   Copy components, and what they need, into the app
            --all                Every component
            --overwrite          Replace the named components even if you changed them

          list [@registry]     Show the components, and which ones the app has

          info                 Show how the Kit is set up in the app
            --json               For programs

          diff [component...]  Show which files differ from this version of the Kit, or, with components
                               (or kit.css), what taking this version's files would change

          remove <component...>
                               Delete components that no other component uses
            --force              Even files you changed

          themes               Show the ready-made themes

          apply <theme>        Use a theme: a ready-made one such as ocean, a file such as my-theme.json,
                               or choices such as slate-violet-r8. Put one together at
                               https://matengo.github.io/NetWasm.UI.Kit/themes
            --overwrite          Replace styles/theme.css even if you changed it

          new <folder> [component...]
                               Create a NetWasm.UI app with the Kit set up
            --theme <theme>      With a theme
            --all                With every component

          registry add <name> <url>
                               Get components from elsewhere too, with: add @<name>/<component>
          registry remove <name>
          registry list
          registry build <folder> <output>
                               Make a registry of your own components

          mcp                  Serve the commands to an AI agent (Model Context Protocol)

        The commands work on the project in this folder. Use --project <path> for another.
        --version shows the version.
        """;

    public static int Run(string[] args, TextWriter output, TextWriter error, Host? host = null)
    {
        try
        {
            return Dispatch(args, output, host ?? Host.Default);
        }
        catch (Exception e) when (e is CliException or IOException or UnauthorizedAccessException)
        {
            error.WriteLine("error: " + e.Message);
            return 1;
        }
    }

    private static int Dispatch(string[] args, TextWriter output, Host host)
    {
        if (args.Length == 0 || args[0] == "help" || args.Any(a => a is "-h" or "--help" or "-?"))
        {
            output.WriteLine(Help);
            return 0;
        }

        var commands = new Commands(Registry.Instance, host, output);
        switch (args[0])
        {
            case "--version":
                output.WriteLine(Registry.Instance.Version);
                return 0;

            case "init":
            {
                var (values, flags, _) = Parse(args, ["--project", "--namespace", "--dir"], ["--overwrite", "--no-agents"], takesNames: false);
                return commands.Init(
                    values.GetValueOrDefault("--project"),
                    values.GetValueOrDefault("--namespace"),
                    values.GetValueOrDefault("--dir"),
                    flags.Contains("--overwrite"),
                    agents: !flags.Contains("--no-agents"));
            }

            case "search":
            {
                var (_, flags, words) = Parse(args, ["--project"], ["--json"], takesNames: true);
                return commands.Search(words, flags.Contains("--json"));
            }

            case "view":
            {
                var (values, flags, names) = Parse(args, ["--project"], ["--json", "--source"], takesNames: true);
                return names is [var name]
                    ? commands.View(values.GetValueOrDefault("--project"), name, flags.Contains("--json"), flags.Contains("--source"))
                    : throw new CliException("Usage: dotnet nwui view <name>, such as dialog");
            }

            case "info":
            {
                var (values, flags, _) = Parse(args, ["--project"], ["--json"], takesNames: false);
                return commands.Info(values.GetValueOrDefault("--project"), flags.Contains("--json"));
            }

            case "mcp":
            {
                Parse(args, [], [], takesNames: false);

                // The protocol is UTF-8 whatever the console is.
                using var questions = new StreamReader(Console.OpenStandardInput());
                using var answers = new StreamWriter(Console.OpenStandardOutput());
                return new McpServer(host).Run(questions, answers);
            }

            case "add":
            {
                var (values, flags, names) = Parse(args, ["--project"], ["--all", "--overwrite"], takesNames: true);
                return commands.Add(values.GetValueOrDefault("--project"), names, flags.Contains("--all"), flags.Contains("--overwrite"));
            }

            case "list":
            {
                var (values, _, names) = Parse(args, ["--project"], [], takesNames: true);
                return names.Count == 0 || (names.Count == 1 && names[0].StartsWith('@'))
                    ? commands.List(values.GetValueOrDefault("--project"), names.FirstOrDefault())
                    : throw new CliException("Usage: dotnet nwui list [@registry]");
            }

            case "diff":
            {
                var (values, _, names) = Parse(args, ["--project"], [], takesNames: true);
                return commands.Diff(values.GetValueOrDefault("--project"), names);
            }

            case "remove":
            {
                var (values, flags, names) = Parse(args, ["--project"], ["--force"], takesNames: true);
                return commands.Remove(values.GetValueOrDefault("--project"), names, flags.Contains("--force"));
            }

            case "themes":
                Parse(args, [], [], takesNames: false);
                return commands.Themes();

            case "apply":
            {
                var (values, flags, names) = Parse(args, ["--project"], ["--overwrite"], takesNames: true);
                return names is [var theme]
                    ? commands.Apply(values.GetValueOrDefault("--project"), theme, flags.Contains("--overwrite"))
                    : throw new CliException("Usage: dotnet nwui apply <theme>, such as ocean or slate-violet-r8");
            }

            case "new":
            {
                var (values, flags, names) = Parse(args, ["--theme"], ["--all"], takesNames: true);
                return names is [var folder, .. var components]
                    ? commands.New(folder, components, flags.Contains("--all"), values.GetValueOrDefault("--theme"))
                    : throw new CliException("Usage: dotnet nwui new <folder> [component...]");
            }

            case "registry":
            {
                var (values, _, names) = Parse(args, ["--project"], [], takesNames: true);
                var project = values.GetValueOrDefault("--project");
                return names switch
                {
                    ["add", var name, var url] => commands.RegistryAdd(project, name, url),
                    ["remove", var name] => commands.RegistryRemove(project, name),
                    ["list"] => commands.RegistryList(project),
                    ["build", var source, var destination] => commands.RegistryBuild(source, destination),
                    _ => throw new CliException("Usage: dotnet nwui registry add <name> <url>, remove <name>, list, or build <folder> <output>"),
                };
            }

            default:
                throw new CliException($"Unknown command '{args[0]}'. See: dotnet nwui --help");
        }
    }

    private static (Dictionary<string, string> Values, HashSet<string> Flags, List<string> Names) Parse(
        string[] args, string[] valueOptions, string[] flagOptions, bool takesNames)
    {
        var values = new Dictionary<string, string>();
        var flags = new HashSet<string>();
        var names = new List<string>();
        for (var i = 1; i < args.Length; i++)
        {
            var arg = args[i];
            if (valueOptions.Contains(arg))
            {
                values[arg] = ++i < args.Length ? args[i] : throw new CliException($"{arg} needs a value.");
            }
            else if (flagOptions.Contains(arg))
            {
                flags.Add(arg);
            }
            else if (arg.StartsWith('-') || !takesNames)
            {
                throw new CliException($"'{args[0]}' does not take '{arg}'. See: dotnet nwui --help");
            }
            else
            {
                names.Add(arg);
            }
        }

        return (values, flags, names);
    }
}
