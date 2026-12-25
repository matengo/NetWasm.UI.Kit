namespace NwUi.Cli;

/// <summary>
/// The Kit's section in the app's AGENTS.md, which AI coding agents read. It is between two comments, so that the rest
/// of the file is the app's own and init can bring the section up to date.
/// </summary>
internal static class AgentInstructions
{
    public const string FileName = "AGENTS.md";

    private const string Begin = "<!-- nwui:begin";
    private const string End = "<!-- nwui:end -->";

    /// <summary>The file with the section added or replaced.</summary>
    public static string Update(string? file, KitState state)
    {
        var section = Section(state);
        if (string.IsNullOrWhiteSpace(file))
        {
            return "# Instructions for AI coding agents\n\n" + section + "\n";
        }

        var newLine = file.Contains("\r\n", StringComparison.Ordinal) ? "\r\n" : "\n";
        section = section.Replace("\n", newLine);
        var begin = file.IndexOf(Begin, StringComparison.Ordinal);
        var end = begin < 0 ? -1 : file.IndexOf(End, begin, StringComparison.Ordinal);
        return end < 0
            ? file.TrimEnd() + newLine + newLine + section + newLine
            : file[..begin] + section + file[(end + End.Length)..];
    }

    private static string Section(KitState state) => $"""
        {Begin}: nwui init replaces what is between this and nwui:end -->
        ## User interface: NetWasm.UI Kit

        The app's components come from [NetWasm.UI Kit](https://matengo.github.io/NetWasm.UI.Kit/), in the manner of
        shadcn/ui. Their source is in `{state.Directory}`, belongs to this app and may be changed.

        - Look for a component before writing one: `dotnet nwui search <words>`, such as `search modal`. It also finds
          whole pages to start from.
        - Read how it is used first: `dotnet nwui view <name>` shows examples and every parameter. Do not guess them
          from shadcn/ui or Blazor.
        - Add it with `dotnet nwui add <name>`. `dotnet nwui info` shows what is here already.
        - In a `.nwui` file: `@using {state.Namespace}`. In C#: `using {state.Namespace};`.
        - Style with Tailwind CSS classes and the theme's colours (`bg-background`, `bg-card`, `bg-primary`,
          `text-muted-foreground`, `border`, `var(--chart-1)`), not `bg-blue-500` or hex values. Themes and dark mode
          depend on it.
        - Write class names out in full. Tailwind finds them by reading the source, so `"p-" + size` gives no CSS.
        - Use `ms-`, `pe-`, `start-` and `text-start`, not `ml-`, `pr-`, `left-` and `text-left`, so that the page also
          works from right to left.
        - A button with only an icon needs an `aria-label`. A form control needs a `Label` or a `FormItem`.
        - `wwwroot/app.css` is generated. Edit `styles/app.css`. Change the theme with `dotnet nwui apply <theme>`.
        - The Kit's documentation in one file: https://matengo.github.io/NetWasm.UI.Kit/llms-full.txt
        - The framework's: https://matengo.github.io/NetWasm.UI/llms-full.txt
        {End}
        """.ReplaceLineEndings("\n");
}
