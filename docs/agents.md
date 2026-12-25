# AI agents

What helps an agent (GitHub Copilot, Claude Code, Cursor and others) build an app with the Kit. All of it has the same
content, made from the components' source and the examples on the site, so it does not go out of date.

| | For |
|---|---|
| `AGENTS.md` in the app | every agent that works in the app. `nwui init` writes a section about the Kit |
| `nwui search`, `nwui view` | agents with a terminal |
| `nwui mcp` | agents that use tools, over the Model Context Protocol |
| [the skill](../skills/netwasm-ui-kit/SKILL.md) | how to work, a page, style, accessibility and pitfalls |
| [llms.txt](https://matengo.github.io/NetWasm.UI.Kit/llms.txt), [llms-full.txt](https://matengo.github.io/NetWasm.UI.Kit/llms-full.txt) | agents that only have the web |

## AGENTS.md

`dotnet nwui init` adds a section to the app's `AGENTS.md`, between `<!-- nwui:begin -->` and `<!-- nwui:end -->`. The rest
of the file is yours. Running `init` with a newer version updates the section, and `--no-agents` leaves the file alone.

## On the command line

```sh
dotnet nwui info               # how the app is set up, and which components it has
dotnet nwui search modal       # components, whole pages and themes, by what they are for
dotnet nwui view dialog        # examples, parts and parameters; --source for the code
dotnet nwui view dashboard     # a whole page
```

They work offline and take `--json`.

## MCP server

`dotnet nwui mcp` has the tools `search`, `view`, `add`, `apply_theme`, `project_info` and `init`. For Claude Code, Cursor and
others, in `.mcp.json` or `.cursor/mcp.json`:

```json
{
  "mcpServers": {
    "nwui": { "command": "dotnet", "args": ["nwui", "mcp"] }
  }
}
```

For VS Code, in `.vscode/mcp.json`:

```json
{
  "servers": {
    "nwui": { "command": "dotnet", "args": ["nwui", "mcp"] }
  }
}
```

An app needs the tool installed (`dotnet tool install NwUi.Cli`). Without it, use `"command": "dnx"` and
`"args": ["--yes", "NwUi.Cli", "mcp"]`.

## Skill

Copy [`skills/netwasm-ui-kit`](../skills/netwasm-ui-kit) to `.github/skills/` or `.claude/skills/` in the app, or let a tool do it:

```sh
npx skills add matengo/NetWasm.UI.Kit
```
