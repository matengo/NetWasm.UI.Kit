using System.Text.Json;
using Xunit;

namespace NwUi.Cli.Tests;

public sealed class CliTests : IDisposable
{
    private const string Csproj = """
        <Project Sdk="NetWasm.Sdk/0.17.1">
          <PropertyGroup>
            <RootNamespace>My.App</RootNamespace>
          </PropertyGroup>
          <ItemGroup>
            <!-- keep me -->
            <PackageReference Include="NwUi.Browser" Version="0.23.0" />
          </ItemGroup>
        </Project>
        """;

    private readonly string app = Directory.CreateTempSubdirectory("nwui-cli-").FullName;

    public CliTests()
    {
        Write("App.csproj", Csproj);
        Write("wwwroot/index.html", "<html><head>\n</head><body></body></html>");
    }

    public void Dispose() => Directory.Delete(app, recursive: true);

    [Fact]
    public void Init_sets_up_styles_the_package_and_nwui_json()
    {
        Assert.Equal(0, Run("init").ExitCode);

        Assert.Equal("@import \"tailwindcss\";\n@import \"./kit.css\";\n", Read("styles/app.css"));
        Assert.Contains("--primary:", Read("styles/kit.css"));
        Assert.Contains("<link rel=\"stylesheet\" href=\"/app.css\" />", Read("wwwroot/index.html"));
        var expected = Csproj.ReplaceLineEndings("\n").Replace(
            "\"0.23.0\" />\n",
            $"\"0.23.0\" />\n    <PackageReference Include=\"NwUi.Tailwind\" Version=\"{Registry.Instance.Version}\" PrivateAssets=\"all\" />\n");
        Assert.Equal(expected, Read("App.csproj").ReplaceLineEndings("\n"));
        using var state = JsonDocument.Parse(Read("nwui.json"));
        Assert.Equal("My.App.Components.UI", state.RootElement.GetProperty("namespace").GetString());
        Assert.Equal("Components/UI", state.RootElement.GetProperty("directory").GetString());
    }

    [Fact]
    public void Init_twice_changes_nothing()
    {
        Run("init");
        var before = Snapshot();

        Assert.Equal(0, Run("init").ExitCode);

        Assert.Equal(before, Snapshot());
    }

    [Fact]
    public void Init_moves_an_app_css_that_tailwinds_output_would_collide_with()
    {
        Write("wwwroot/app.css", "button { color: red; }");
        Write("wwwroot/index.html", "<html><head><link rel=\"stylesheet\" href=\"/app.css\"></head></html>");
        var html = Read("wwwroot/index.html");

        Run("init");

        Assert.False(File.Exists(Full("wwwroot/app.css")));
        Assert.Equal("button { color: red; }", Read("styles/site.css"));
        Assert.Equal("@import \"tailwindcss\";\n@import \"./site.css\" layer(base);\n@import \"./kit.css\";\n", Read("styles/app.css"));
        Assert.Equal(html, Read("wwwroot/index.html"));
    }

    [Fact]
    public void Init_keeps_what_an_existing_input_file_has()
    {
        Write("styles/app.css", "@import 'tailwindcss' source(none);\n@source '../Pages';\n");

        Run("init");

        Assert.Equal("@import 'tailwindcss' source(none);\n@import \"./kit.css\";\n@source '../Pages';\n", Read("styles/app.css"));
    }

    [Fact]
    public void Add_copies_components_with_dependencies_in_the_apps_namespace()
    {
        Run("init", "--namespace", "Acme.Ui", "--dir", "Ui");

        Assert.Equal(0, Run("add", "AlertDialog").ExitCode);

        Assert.True(File.Exists(Full("Ui/Button/Button.nwui")) || File.Exists(Full("Ui/Button/Button.cs")));
        Assert.True(Directory.Exists(Full("Ui/AlertDialog")));
        Assert.False(File.Exists(Full("Ui/AlertDialog/component.json")));
        Assert.Contains("Copyright (c) 2023 shadcn", Read("Ui/LICENSE.txt"));
        Assert.Contains("<PackageReference Include=\"NwUi.Primitives\" Version=\"0.23.0\" />", Read("App.csproj"));
        foreach (var file in Directory.EnumerateFiles(Full("Ui"), "*", SearchOption.AllDirectories).Where(f => !f.EndsWith(".txt", StringComparison.Ordinal)))
        {
            Assert.DoesNotContain("NwUi.Kit", File.ReadAllText(file));
            Assert.Contains("namespace Acme.Ui", File.ReadAllText(file));
        }
    }

    [Fact]
    public void The_icons_come_in_the_kits_version_not_the_apps_nwui_version()
    {
        Run("init");
        Run("add", "select");

        Assert.Contains($"<PackageReference Include=\"NwUi.Icons\" Version=\"{Registry.Instance.Version}\" />", Read("App.csproj"));
    }

    [Fact]
    public void Add_keeps_changed_files_until_told_to_overwrite()
    {
        Run("init");
        Run("add", "separator", "badge");
        var separator = Directory.GetFiles(Full("Components/UI/Separator"))[0];
        var original = File.ReadAllText(separator);
        File.AppendAllText(separator, "// mine\n");

        var kept = Run("add", "separator");

        Assert.Equal(1, kept.ExitCode);
        Assert.Contains("--overwrite", kept.Output);
        Assert.EndsWith("// mine\n", File.ReadAllText(separator));
        Assert.Contains("[installed, modified]", Line(Run("list").Output, "separator"));
        Assert.Contains("[installed]", Line(Run("list").Output, "badge"));

        Assert.Equal(0, Run("add", "separator", "--overwrite").ExitCode);
        Assert.Equal(original, File.ReadAllText(separator));
    }

    [Fact]
    public void Overwrite_leaves_changed_dependencies_alone()
    {
        Run("init");
        Run("add", "alertdialog");
        var button = Directory.GetFiles(Full("Components/UI/Button"))[0];
        File.AppendAllText(button, "// mine\n");

        Assert.Equal(0, Run("add", "alertdialog", "--overwrite").ExitCode);

        Assert.EndsWith("// mine\n", File.ReadAllText(button));
    }

    [Fact]
    public void Add_updates_files_from_an_older_version_that_were_not_changed()
    {
        Run("init");
        Run("add", "separator");
        var separator = Directory.GetFiles(Full("Components/UI/Separator"))[0];
        var current = File.ReadAllText(separator);
        var relative = Path.GetRelativePath(app, separator).Replace('\\', '/');
        var state = KitState.Load(app)!;
        state.Write(app, relative, "// from an older version\n", overwrite: true);
        state.Save(app);
        File.WriteAllText(separator, "// from an older version\r\n"); // git may have converted it

        Assert.Equal(0, Run("add", "separator").ExitCode);

        Assert.Equal(current, File.ReadAllText(separator));
    }

    [Fact]
    public void Packages_go_to_central_package_management_when_the_app_uses_it()
    {
        Write("App.csproj", Csproj.Replace(" Version=\"0.23.0\"", ""));
        Write("Directory.Packages.props", """
            <Project>
              <PropertyGroup><ManagePackageVersionsCentrally>true</ManagePackageVersionsCentrally></PropertyGroup>
              <ItemGroup>
                <PackageVersion Include="NwUi.Browser" Version="0.23.0" />
              </ItemGroup>
            </Project>
            """);

        Run("init");
        Run("add", "dialog");

        Assert.Contains("<PackageReference Include=\"NwUi.Primitives\" />", Read("App.csproj"));
        Assert.Contains("<PackageVersion Include=\"NwUi.Primitives\" Version=\"0.23.0\" />", Read("Directory.Packages.props"));
        Assert.Contains($"<PackageVersion Include=\"NwUi.Tailwind\" Version=\"{Registry.Instance.Version}\" />", Read("Directory.Packages.props"));
    }

    [Theory]
    [InlineData("0.22.3", "NwUi 0.22.3")]
    [InlineData("1.0.0", "NwUi 1.0.0")]
    public void A_nwui_version_the_components_are_not_for_is_an_error(string version, string expected)
    {
        Write("App.csproj", Csproj.Replace("0.23.0", version));

        var result = Run("init");

        Assert.Equal(1, result.ExitCode);
        Assert.Contains(expected, result.Error);
        Assert.False(Directory.Exists(Full("styles")));
    }

    [Theory]
    [InlineData("add", "nope")]
    [InlineData("add")]
    [InlineData("add", "button")] // before init
    [InlineData("list", "button")]
    [InlineData("init", "--dir", "../elsewhere")]
    [InlineData("init", "--namespace", "not a namespace")]
    [InlineData("frobnicate")]
    public void Mistakes_give_an_error_and_change_nothing(params string[] args)
    {
        var before = Snapshot();

        var result = Run(args);

        Assert.Equal(1, result.ExitCode);
        Assert.StartsWith("error: ", result.Error);
        Assert.Equal(before, Snapshot());
    }

    [Fact]
    public void The_registry_is_written_as_json()
    {
        Registry.Instance.WriteJson(Full("r"));

        using var index = JsonDocument.Parse(Read("r/index.json"));
        var items = index.RootElement.GetProperty("items").EnumerateArray().ToList();
        Assert.Equal(Registry.Instance.Items.Count(), items.Count);
        foreach (var item in items)
        {
            using var component = JsonDocument.Parse(Read("r/" + item.GetProperty("url").GetString()));
            Assert.All(component.RootElement.GetProperty("files").EnumerateArray(), f => Assert.NotEmpty(f.GetProperty("content").GetString()!));
        }
    }

    private static string Line(string output, string name) =>
        output.Split('\n').Single(l => l.StartsWith(name + " ", StringComparison.Ordinal));

    private (int ExitCode, string Output, string Error) Run(params string[] args)
    {
        using var output = new StringWriter();
        using var error = new StringWriter();
        var exitCode = CommandLine.Run([.. args, "--project", app], output, error);
        return (exitCode, output.ToString(), error.ToString());
    }

    private string Snapshot() => string.Join('\n', Directory.EnumerateFiles(app, "*", SearchOption.AllDirectories)
        .Order(StringComparer.Ordinal).Select(f => f + "\n" + File.ReadAllText(f)));

    private string Full(string path) => Path.Combine(app, path);

    private string Read(string path) => File.ReadAllText(Full(path));

    private void Write(string path, string content)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(Full(path))!);
        File.WriteAllText(Full(path), content);
    }
}
