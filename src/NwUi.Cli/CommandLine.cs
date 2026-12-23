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

          add <component...>   Copy components, and what they need, into the app
            --all                Every component
            --overwrite          Replace the named components even if you changed them

          list                 Show the components, and which ones the app has

        Every command takes --project <path> (default: the project in this folder).
        --version shows the version.
        """;

    public static int Run(string[] args, TextWriter output, TextWriter error)
    {
        try
        {
            return Dispatch(args, output);
        }
        catch (Exception e) when (e is CliException or IOException or UnauthorizedAccessException)
        {
            error.WriteLine("error: " + e.Message);
            return 1;
        }
    }

    private static int Dispatch(string[] args, TextWriter output)
    {
        if (args.Length == 0 || args[0] == "help" || args.Any(a => a is "-h" or "--help" or "-?"))
        {
            output.WriteLine(Help);
            return 0;
        }

        var commands = new Commands(Registry.Instance, output);
        switch (args[0])
        {
            case "--version":
                output.WriteLine(Registry.Instance.Version);
                return 0;

            case "init":
            {
                var (values, flags, _) = Parse(args, ["--project", "--namespace", "--dir"], ["--overwrite"], takesNames: false);
                return commands.Init(
                    values.GetValueOrDefault("--project"),
                    values.GetValueOrDefault("--namespace"),
                    values.GetValueOrDefault("--dir"),
                    flags.Contains("--overwrite"));
            }

            case "add":
            {
                var (values, flags, names) = Parse(args, ["--project"], ["--all", "--overwrite"], takesNames: true);
                return commands.Add(values.GetValueOrDefault("--project"), names, flags.Contains("--all"), flags.Contains("--overwrite"));
            }

            case "list":
                return commands.List(Parse(args, ["--project"], [], takesNames: false).Values.GetValueOrDefault("--project"));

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
