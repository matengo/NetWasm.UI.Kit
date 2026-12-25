using System.Text.Json.Nodes;
using Xunit;

namespace NwUi.Cli.Tests;

/// <summary>What the tool does for AI agents: finding and reading documentation, the MCP server and AGENTS.md.</summary>
public sealed class AgentTests : IDisposable
{
    private readonly string app = Directory.CreateTempSubdirectory("nwui-agents-").FullName;

    public AgentTests() => File.WriteAllText(
        Path.Combine(app, "MyApp.csproj"),
        """
        <Project Sdk="NetWasm.Sdk">
          <ItemGroup>
            <PackageReference Include="NwUi" Version="0.23.0" />
          </ItemGroup>
        </Project>
        """);

    public void Dispose() => Directory.Delete(app, recursive: true);

    [Theory]
    [InlineData("dialog", "modal", "popup")]
    [InlineData("chart", "sales graph")]
    [InlineData("dropzone", "upload files")]
    [InlineData("sheet", "drawer")]
    [InlineData("toast", "sonner", "notifications")]
    [InlineData("login", "login page")]
    [InlineData("ocean", "ocean")]
    public void Search_finds_things_by_what_people_call_them(string name, params string[] queries)
    {
        foreach (var query in queries)
        {
            var found = JsonNode.Parse(Run("search", query, "--json"))!.AsArray();
            Assert.Contains(name, found.Take(2).Select(r => (string?)r!["name"]));
        }
    }

    [Fact]
    public void Search_without_words_shows_everything_and_with_unknown_ones_nothing()
    {
        var all = JsonNode.Parse(Run("search", "--json"))!.AsArray();

        Assert.Equal(["component", "example", "theme"], all.Select(r => (string?)r!["kind"]).Distinct());
        Assert.Empty(JsonNode.Parse(Run("search", "xyzzy", "--json"))!.AsArray());
    }

    [Fact]
    public void View_shows_how_every_component_example_and_theme_is_used()
    {
        foreach (var result in JsonNode.Parse(Run("search", "--json"))!.AsArray())
        {
            var text = Run("view", (string)result!["name"]!);

            Assert.StartsWith("# ", text);
            Assert.Contains("```sh\ndotnet nwui ", text);
            if ((string?)result["kind"] == "component")
            {
                Assert.Contains("## Examples", text);
                Assert.Contains("## Parts", text);
            }
        }
    }

    [Fact]
    public void View_gives_examples_and_parameters_as_json_and_the_source_when_asked()
    {
        var button = JsonNode.Parse(Run("view", "Button", "--json"))!;

        Assert.Equal("dotnet nwui add button", (string?)button["command"]);
        Assert.Contains("<Button", (string?)button["examples"]![0]!["source"]);
        Assert.Contains("Variant", button["parts"]![0]!["parameters"]!.AsArray().Select(p => (string?)p!["name"]));
        Assert.Null(button["files"]);
        Assert.Contains("### Button/Button.nwui", Run("view", "button", "--source"));
    }

    [Fact]
    public void Init_tells_agents_about_the_kit_and_leaves_the_rest_of_the_file_alone()
    {
        var file = Path.Combine(app, "AGENTS.md");
        File.WriteAllText(file, "# My rules\r\n\r\nBe kind.\r\n");

        Run("init", "--project", app);

        var text = File.ReadAllText(file);
        Assert.StartsWith("# My rules\r\n\r\nBe kind.\r\n\r\n<!-- nwui:begin", text);
        Assert.Contains("@using MyApp.Components.UI", text);
        Assert.DoesNotContain("\n", text.Replace("\r\n", ""));

        // An older version's section is replaced where it is.
        File.WriteAllText(file, "Before\n<!-- nwui:begin old -->\nold\n<!-- nwui:end -->\nAfter\n");
        Run("init", "--project", app);

        text = File.ReadAllText(file);
        Assert.StartsWith("Before\n<!-- nwui:begin", text);
        Assert.EndsWith("<!-- nwui:end -->\nAfter\n", text);
        Assert.DoesNotContain("old", text[..60]);
    }

    [Fact]
    public void Init_can_leave_agents_out_of_it()
    {
        Run("init", "--no-agents", "--project", app);

        Assert.False(File.Exists(Path.Combine(app, "AGENTS.md")));
    }

    [Fact]
    public void Info_tells_how_the_kit_is_set_up()
    {
        Assert.False((bool)JsonNode.Parse(Run("info", "--json", "--project", app))!["ready"]!);
        Run("init", "--project", app);
        Run("add", "button", "--project", app);

        var info = JsonNode.Parse(Run("info", "--json", "--project", app))!;

        Assert.Equal("MyApp.Components.UI", (string?)info["namespace"]);
        Assert.Equal(["button"], info["components"]!.AsArray().Select(c => (string?)c));
        Assert.Contains("Components  button", Run("info", "--project", app));
    }

    [Fact]
    public void An_agent_can_set_up_an_app_through_the_mcp_server()
    {
        var project = app.Replace("\\", "\\\\");
        var answers = Serve(
            """{"jsonrpc":"2.0","id":1,"method":"initialize","params":{"protocolVersion":"2025-03-26"}}""",
            """{"jsonrpc":"2.0","method":"notifications/initialized"}""",
            """{"jsonrpc":"2.0","id":"list","method":"tools/list"}""",
            Call("init", $$"""{"project":"{{project}}"}"""),
            Call("search", """{"query":"modal"}"""),
            Call("view", """{"name":"dialog"}"""),
            Call("add", $$"""{"names":["dialog"],"project":"{{project}}"}"""),
            Call("apply_theme", $$"""{"theme":"ocean","project":"{{project}}"}"""),
            Call("project_info", $$"""{"project":"{{project}}"}"""));

        Assert.Equal(8, answers.Count);
        Assert.Equal("2025-03-26", (string?)answers[0]["result"]!["protocolVersion"]);
        Assert.Equal("list", (string?)answers[1]["id"]);
        Assert.All(answers[1]["result"]!["tools"]!.AsArray(), t => Assert.Equal("object", (string?)t!["inputSchema"]!["type"]));
        Assert.All(answers.Skip(2), a => Assert.False((bool)a["result"]!["isError"]!));
        Assert.Contains("ocean", Text(answers[7]));
        Assert.Contains("dialog", Text(answers[7]));
        Assert.True(File.Exists(Path.Combine(app, "Components", "UI", "Dialog", "Dialog.nwui")) || Directory.Exists(Path.Combine(app, "Components", "UI", "Dialog")));
    }

    [Fact]
    public void The_mcp_server_answers_mistakes_and_goes_on()
    {
        var answers = Serve(
            "not json",
            "[]",
            """{"jsonrpc":"2.0","id":1,"method":"nope"}""",
            Call("nope", "{}"),
            Call("view", "{}"),
            Call("view", """{"name":5}"""),
            Call("add", """{"names":[null]}"""),
            Call("view", """{"name":"nope"}"""),
            """{"jsonrpc":"2.0","id":2,"method":"ping"}""");

        Assert.Equal([-32700, -32600, -32601], answers.Take(3).Select(a => (int)a["error"]!["code"]!));
        Assert.All(answers.Skip(3).Take(5), a => Assert.True((bool)a["result"]!["isError"]!));
        Assert.Equal(2, (int)answers[8]["id"]!);
    }

    private static string Call(string tool, string arguments) =>
        $$$"""{"jsonrpc":"2.0","id":1,"method":"tools/call","params":{"name":"{{{tool}}}","arguments":{{{arguments}}}}}""";

    private static string Text(JsonNode answer) => (string)answer["result"]!["content"]![0]!["text"]!;

    private static List<JsonNode> Serve(params string[] messages)
    {
        using var output = new StringWriter();
        new McpServer(NoHost).Run(new StringReader(string.Join('\n', messages)), output);
        return [.. output.ToString().TrimEnd('\n').Split('\n').Select(l => JsonNode.Parse(l)!)];
    }

    private static string Run(params string[] args)
    {
        using var output = new StringWriter { NewLine = "\n" };
        using var error = new StringWriter();
        Assert.True(CommandLine.Run(args, output, error, NoHost) == 0, error.ToString());
        return output.ToString();
    }

    private static Host NoHost { get; } = new(_ => throw new InvalidOperationException(), _ => throw new InvalidOperationException());
}
