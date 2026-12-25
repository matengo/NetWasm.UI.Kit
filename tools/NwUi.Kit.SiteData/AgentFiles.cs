using System.Text;
using NwUi.Cli;

namespace NwUi.Kit.SiteData;

/// <summary>
/// The site as text for AI agents, which cannot run it: llms.txt (https://llmstxt.org) links to a Markdown file for
/// every component and example, and llms-full.txt has it all in one file.
/// </summary>
internal static class AgentFiles
{
    private const string Site = "https://matengo.github.io/NetWasm.UI.Kit/";

    public static void Write(string folder, string skill, IReadOnlyList<ComponentDoc> components)
    {
        // The skill starts with metadata between two lines of dashes.
        var guide = skill[(skill.IndexOf("\n---\n", StringComparison.Ordinal) + 5)..].Trim();
        var themes = string.Concat(ThemeGallery.All.Select(t => $"- `dotnet nwui apply {t.Theme.Name}`: {t.Description}\n"));

        var index = new StringBuilder($"""
            # NetWasm.UI Kit

            > Styled, accessible components for NetWasm.UI, a C# framework compiled to WebAssembly. The `nwui` tool copies them into an app as source: C#, Tailwind CSS and no JavaScript.

            Read the guide first. In an app, `dotnet nwui search`, `dotnet nwui view <name>` and the MCP server `dotnet nwui mcp` have the same documentation, for the version the app uses.

            ## Guide

            - [Guide for agents]({Site}guide.md): how to work, a page, style, accessibility, pitfalls
            - [Everything in one file]({Site}llms-full.txt)
            - [NetWasm.UI](https://matengo.github.io/NetWasm.UI/llms.txt): the framework

            ## Components


            """.ReplaceLineEndings("\n"));
        var full = new StringBuilder(guide).Append("\n\n## Themes\n\n").Append(themes);
        foreach (var component in components)
        {
            var text = component.Markdown();
            Save(component.Name + ".md", text);
            index.Append($"- [{component.Title}]({Site}{component.Name}.md): {component.Description}\n");
            full.Append("\n---\n\n").Append(text);
        }

        index.Append("\n## Whole pages\n\n");
        foreach (var example in FullExample.All)
        {
            var text = example.Markdown();
            Save("examples/" + example.Name + ".md", text);
            index.Append($"- [{example.Name}]({Site}examples/{example.Name}.md): {example.Description}\n");
            full.Append("\n---\n\n").Append(text);
        }

        index.Append("\n## Themes\n\n").Append(themes);
        Save("guide.md", guide + "\n");
        Save("llms.txt", index.ToString());
        Save("llms-full.txt", full.ToString());

        void Save(string name, string text)
        {
            var file = Path.Combine(folder, name);
            Directory.CreateDirectory(Path.GetDirectoryName(file)!);
            File.WriteAllText(file, text);
        }
    }
}
