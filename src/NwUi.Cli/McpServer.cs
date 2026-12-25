using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace NwUi.Cli;

/// <summary>
/// The tool as a Model Context Protocol server on standard input and output (<c>nwui mcp</c>), for AI agents that
/// prefer tools to a command line. One JSON-RPC message per line. Its tools are the commands.
/// </summary>
internal sealed class McpServer(Host host)
{
    // The newest first. What this server uses is the same in all of them.
    private static readonly string[] ProtocolVersions = ["2025-06-18", "2025-03-26", "2024-11-05"];

    private static readonly string Instructions = """
        NetWasm.UI Kit: styled, accessible components for NetWasm.UI apps (C# compiled to WebAssembly), copied into the
        app as source. Call project_info first. Before writing any user interface, call search for what you need, then
        view to get its examples and parameters: they differ from shadcn/ui and Blazor. Then call add. Style with
        Tailwind CSS and the theme's colours, such as bg-primary and text-muted-foreground.
        """.ReplaceLineEndings(" ");

    private const string Project = """ "project": { "type": "string", "description": "The app's folder; default the current one" } """;

    private static readonly JsonSerializerOptions Json = new() { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    private static readonly Tool[] Tools =
    [
        new("search", "Find components, whole-page examples and themes by what they are for, such as \"modal\" or \"sales chart\". Without a query: everything there is.", true,
            """ "query": { "type": "string", "description": "Words for what is needed" } """, []),
        new("view", "Show how a component is used: examples, and every part and parameter. Also shows a whole-page example or a theme.", true,
            """ "name": { "type": "string", "description": "A name from search, such as dialog" }, "source": { "type": "boolean", "description": "Also the component's source code" }, """ + Project, ["name"]),
        new("add", "Copy components, and what they need, into the app. Files the app has changed are kept.", false,
            """ "names": { "type": "array", "items": { "type": "string" }, "description": "Names from search, such as dialog and form" }, """ + Project, ["names"]),
        new("apply_theme", "Use a theme in the app: a ready-made one, or choices such as slate-violet-r8.", false,
            """ "theme": { "type": "string", "description": "A name from search, or choices" }, """ + Project, ["theme"]),
        new("project_info", "Show how the Kit is set up in the app: namespace, folder, theme and the components it has.", true, Project, []),
        new("init", "Set the Kit up in a NetWasm.UI app: Tailwind CSS, the design tokens and nwui.json. Once, before add.", false, Project, []),
    ];

    private sealed record Tool(string Name, string Description, bool ReadOnly, string Properties, string[] Required);

    /// <summary>Answers until the input ends.</summary>
    public int Run(TextReader input, TextWriter output)
    {
        while (input.ReadLine() is { } line)
        {
            if (line.Length > 0 && Answer(line) is { } answer)
            {
                output.Write(answer.ToJsonString(Json) + "\n");
                output.Flush();
            }
        }

        return 0;
    }

    private JsonObject? Answer(string line)
    {
        JsonObject? message;
        try
        {
            message = JsonNode.Parse(line) as JsonObject;
        }
        catch (JsonException)
        {
            return Error(null, -32700, "This is not JSON.");
        }

        if (message is null)
        {
            return Error(null, -32600, "This is not a request.");
        }

        // A notification has no id and gets no answer.
        if (!message.TryGetPropertyValue("id", out var id))
        {
            return null;
        }

        return message["method"]?.ToString() switch
        {
            "initialize" => Result(id, new JsonObject
            {
                ["protocolVersion"] = ProtocolVersions.FirstOrDefault(v => v == (message["params"] as JsonObject)?["protocolVersion"]?.ToString()) ?? ProtocolVersions[0],
                ["capabilities"] = new JsonObject { ["tools"] = new JsonObject() },
                ["serverInfo"] = new JsonObject { ["name"] = "nwui", ["title"] = "NetWasm.UI Kit", ["version"] = Registry.Instance.Version },
                ["instructions"] = Instructions,
            }),
            "ping" => Result(id, []),
            "tools/list" => Result(id, new JsonObject { ["tools"] = new JsonArray([.. Tools.Select(Describe)]) }),
            "tools/call" => Call(id, message["params"] as JsonObject ?? []),
            var method => Error(id, -32601, $"There is no method {method}."),
        };
    }

    private JsonObject Call(JsonNode? id, JsonObject parameters)
    {
        using var output = new StringWriter { NewLine = "\n" };
        var commands = new Commands(Registry.Instance, host, output);
        var failed = false;
        try
        {
            var arguments = parameters["arguments"] as JsonObject ?? [];
            var project = arguments["project"]?.GetValue<string>();

            // The exit code only tells about files that were kept because the app has changed them. So does the output.
            _ = parameters["name"]?.ToString() switch
            {
                "search" => commands.Search(arguments["query"]?.GetValue<string>() is { Length: > 0 } query ? [query] : [], json: false),
                "view" => commands.View(project, Text("name"), json: false, arguments["source"]?.GetValue<bool>() ?? false),
                "add" => commands.Add(project, arguments["names"]?.AsArray().Select(n => n?.GetValue<string>() ?? throw new CliException("'names' has an empty name.")).ToList() ?? [], all: false, overwrite: false),
                "apply_theme" => commands.Apply(project, Text("theme"), overwrite: false),
                "project_info" => commands.Info(project, json: false),
                "init" => commands.Init(project, ns: null, directory: null, overwrite: false),
                var name => throw new CliException($"There is no tool {name}."),
            };

            string Text(string name) => arguments[name]?.GetValue<string>() ?? throw new CliException($"'{name}' is missing.");
        }
        catch (Exception e) when (e is CliException or IOException or UnauthorizedAccessException or InvalidOperationException or FormatException)
        {
            output.WriteLine("error: " + e.Message);
            failed = true;
        }

        return Result(id, new JsonObject
        {
            ["content"] = new JsonArray(new JsonObject { ["type"] = "text", ["text"] = output.ToString() }),
            ["isError"] = failed,
        });
    }

    private static JsonNode Describe(Tool tool) => new JsonObject
    {
        ["name"] = tool.Name,
        ["description"] = tool.Description,
        ["inputSchema"] = new JsonObject
        {
            ["type"] = "object",
            ["properties"] = JsonNode.Parse("{" + tool.Properties + "}"),
            ["required"] = new JsonArray([.. tool.Required.Select(r => (JsonNode)r)]),
        },
        ["annotations"] = new JsonObject { ["readOnlyHint"] = tool.ReadOnly, ["destructiveHint"] = false },
    };

    private static JsonObject Result(JsonNode? id, JsonObject result) =>
        new() { ["jsonrpc"] = "2.0", ["id"] = id?.DeepClone(), ["result"] = result };

    private static JsonObject Error(JsonNode? id, int code, string message) =>
        new() { ["jsonrpc"] = "2.0", ["id"] = id?.DeepClone(), ["error"] = new JsonObject { ["code"] = code, ["message"] = message } };
}
