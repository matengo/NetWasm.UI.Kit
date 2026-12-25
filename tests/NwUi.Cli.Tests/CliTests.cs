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
    [InlineData("apply", "slate")] // before init
    [InlineData("diff")]
    [InlineData("remove", "button")]
    [InlineData("registry", "add", "acme", "https://acme.test/r")]
    [InlineData("registry")]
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

    [Theory]
    [InlineData("apply", "purple")]
    [InlineData("apply")]
    [InlineData("diff", "badge")]
    [InlineData("diff", "theme.css")]
    [InlineData("remove")]
    [InlineData("remove", "badge")]
    [InlineData("remove", "button")] // alertdialog uses it
    [InlineData("add", "@acme/rating")]
    [InlineData("add", "@acme")]
    [InlineData("add", "@acme/../button")]
    [InlineData("list", "@acme")]
    [InlineData("registry", "add", "acme", "http://acme.test/r")]
    [InlineData("registry", "add", "acme", "file:///c:/r")]
    [InlineData("registry", "add", "nwui", "https://acme.test/r")]
    [InlineData("registry", "add", "button", "https://acme.test/r")]
    [InlineData("registry", "add", "../x", "https://acme.test/r")]
    [InlineData("registry", "add", "acme", "https://nowhere.test/r")]
    [InlineData("registry", "remove", "acme")]
    public void Mistakes_in_an_app_with_components_change_nothing_either(params string[] args)
    {
        Run("init");
        Run("add", "alertdialog");

        Mistakes_give_an_error_and_change_nothing(args);
    }

    [Fact]
    public void Apply_takes_a_ready_made_theme_or_a_file_of_your_own()
    {
        Run("init");

        Assert.Equal(0, Run("apply", "Ocean").ExitCode);
        Assert.Contains("\"theme\": \"ocean\"", Read("nwui.json"));

        Write("themes/mine.json", """{ "name": "mine", "title": "Mine", "author": "me", "description": "Mine.", "theme": "rose", "dark": { "--card": "oklch(0.2 0.05 15)" } }""");
        Assert.Equal(0, Run("apply", Full("themes/mine.json")).ExitCode);
        Assert.Contains("--card: oklch(0.2 0.05 15);", Read("styles/theme.css"));
        Assert.Contains("\"theme\": \"themes/mine.json\"", Read("nwui.json"));

        // init and diff follow the file.
        Write("themes/mine.json", Read("themes/mine.json").Replace("rose", "rose-r4"));
        Assert.Contains("styles/theme.css", Run("diff").Output);
        Assert.Equal(0, Run("init").ExitCode);
        Assert.Contains("--radius: 0.25rem;", Read("styles/theme.css"));
    }

    [Fact]
    public void Apply_writes_a_theme_that_init_keeps_up_to_date()
    {
        Run("init");

        Assert.Equal(0, Run("apply", "r8-violet-slate").ExitCode);

        Assert.Equal("@import \"tailwindcss\";\n@import \"./kit.css\";\n@import \"./theme.css\";\n", Read("styles/app.css"));
        Assert.Contains("  --radius: 0.5rem;\n", Read("styles/theme.css"));
        Assert.Equal("slate-violet-r8", KitState.Load(app)!.Theme);

        // Another theme replaces it, unless it was changed.
        Assert.Equal(0, Run("apply", "rose").ExitCode);
        Assert.DoesNotContain("--radius", Read("styles/theme.css"));
        var rose = Read("styles/theme.css");
        Write("styles/theme.css", rose + "/* mine */\n");
        var before = Snapshot();
        Assert.Equal(1, Run("apply", "blue").ExitCode);
        Assert.Equal(before, Snapshot());
        Assert.Contains("styles/theme.css (by you)", Run("diff").Output);
        Assert.Equal(0, Run("apply", "blue", "--overwrite").ExitCode);

        File.Delete(Full("styles/theme.css"));
        Assert.Equal(0, Run("init").ExitCode);
        Assert.Contains("The theme blue,", Read("styles/theme.css"));
    }

    [Fact]
    public void Diff_tells_your_changes_from_the_versions()
    {
        Run("init");
        Run("add", "alertdialog", "badge", "separator");
        Assert.Contains("Everything is as", Run("diff").Output);

        var badge = "Components/UI/Badge/" + Path.GetFileName(Directory.GetFiles(Full("Components/UI/Badge"))[0]);
        var separator = badge.Replace("Badge", "Separator");
        var original = Read(badge).ReplaceLineEndings("\n");
        Write(badge, original + "// mine\n");
        var state = KitState.Load(app)!;
        state.Write(app, separator, "// older\n", overwrite: true);
        state.Write(app, "Components/UI/Separator/Gone.cs", "// was here\n", overwrite: true);
        state.Save(app);

        var summary = Run("diff");

        Assert.Equal(0, summary.ExitCode);
        Assert.Contains($"  changed  {badge} (by you)", summary.Output);
        Assert.Contains($"  update   {separator}", summary.Output);
        Assert.Contains("  gone     Components/UI/Separator/Gone.cs", summary.Output);
        var last = original.TrimEnd('\n').Split('\n');
        Assert.Equal(
            $"--- a/{badge}\n+++ b/{badge}\n@@ -{last.Length - 2},4 +{last.Length - 2},3 @@\n {last[^3]}\n {last[^2]}\n {last[^1]}\n-// mine\n",
            Run("diff", "badge").Output.ReplaceLineEndings("\n"));
        Assert.Contains("No differences.", Run("diff", "kit.css").Output);
    }

    [Fact]
    public void Remove_deletes_what_is_untouched_and_says_what_is_left_over()
    {
        Run("init");
        Run("add", "badge");
        var before = Snapshot();
        Run("add", "alertdialog");

        var removed = Run("remove", "alertdialog");

        Assert.Equal(0, removed.ExitCode);
        Assert.False(Directory.Exists(Full("Components/UI/AlertDialog")));
        Assert.Contains("dotnet nwui remove button", removed.Output);
        Assert.Contains("the package NwUi.Primitives", removed.Output);
        Assert.Equal(0, Run("remove", "button").ExitCode);
        Assert.Equal(before, Snapshot().Replace("    <PackageReference Include=\"NwUi.Primitives\" Version=\"0.23.0\" />" + (Read("App.csproj").Contains('\r') ? "\r\n" : "\n"), ""));

        var badge = Directory.GetFiles(Full("Components/UI/Badge"))[0];
        File.AppendAllText(badge, "// mine\n");
        Assert.Equal(1, Run("remove", "badge").ExitCode);
        Assert.True(File.Exists(badge));
        Assert.Equal(0, Run("remove", "badge", "--force").ExitCode);
        Assert.False(File.Exists(badge));
    }

    [Fact]
    public void New_creates_the_app_from_the_template_and_sets_it_up()
    {
        var calls = new List<string>();
        var folder = Full("Shop");
        var host = new Host(_ => throw new InvalidOperationException(), arguments =>
        {
            calls.Add(string.Join(' ', arguments));
            Write("Shop/Shop.csproj", Csproj);
            return 0;
        });

        var (exitCode, _, error) = RunWith(host, "new", folder, "badge", "--theme", "slate");

        Assert.Equal("", error);
        Assert.Equal(0, exitCode);
        Assert.Equal(
            [
                $"new install NwUi.Templates@{Registry.Instance.NwUiToolsVersion} --force",
                $"new netwasm-ui -o {folder}",
                $"tool install NwUi.Cli --version {Registry.Instance.Version} --tool-manifest {Path.Combine(folder, ".config", "dotnet-tools.json")}",
            ],
            calls);
        Assert.True(Directory.Exists(Full("Shop/Components/UI/Badge")));
        Assert.Contains("The theme slate,", Read("Shop/styles/theme.css"));

        // Mistakes do not get as far as dotnet.
        calls.Clear();
        Assert.Equal(1, RunWith(host, "new", folder).ExitCode);
        Assert.Equal(1, RunWith(host, "new", Full("Other"), "nope").ExitCode);
        Assert.Equal(1, RunWith(host, "new", Full("Other"), "--theme", "purple").ExitCode);
        Assert.Empty(calls);
    }

    [Fact]
    public void A_registry_can_be_built_added_used_and_removed()
    {
        Write("src/registry.json", """{ "namespace": "Acme.Kit", "version": "1.2.0", "packages": { "Acme.Core": "[3.1.0, 4.0.0)" } }""");
        Write("src/LICENSE", "Acme's licence");
        Write("src/Rating/component.json", """
            { "name": "rating", "title": "Rating", "description": "Stars", "files": ["Rating.cs"],
              "dependencies": { "nuget": ["NwUi", "Acme.Core"] }, "registryDependencies": ["star", "@nwui/button"] }
            """);
        Write("src/Rating/Rating.cs", "using NwUi.Kit;\nnamespace Acme.Kit;\nclass Rating;\n");
        Write("src/Star/component.json", """
            { "name": "star", "title": "Star", "description": "One", "files": ["Star.cs"],
              "dependencies": { "nuget": ["NwUi"] }, "registryDependencies": [] }
            """);
        Write("src/Star/Star.cs", "namespace Acme.Kit;\nclass Star;\n");
        Assert.Equal(0, Run("registry", "build", Full("src"), Full("acme.test")).ExitCode);
        Run("init");
        Run("add", "badge");

        Assert.Equal(0, Run("registry", "add", "@my-acme", "https://acme.test").ExitCode);
        Assert.Contains("@my-acme/rating  Stars", Run("list", "@my-acme").Output);
        Assert.Equal(0, Run("add", "@my-acme/rating").ExitCode);

        Assert.Equal("using My.App.Components.UI;\nnamespace My.App.Components.UI.MyAcme;\nclass Rating;\n", Read("Components/UI/@my-acme/Rating/Rating.cs"));
        Assert.Equal("Acme's licence", Read("Components/UI/@my-acme/LICENSE.txt"));
        Assert.True(Directory.Exists(Full("Components/UI/Button")));
        Assert.Contains("<PackageReference Include=\"Acme.Core\" Version=\"3.1.0\" />", Read("App.csproj"));
        Assert.Contains("[installed]", Line(Run("list", "@my-acme").Output, "@my-acme/star"));

        // A newer version shows up in diff, and add takes it.
        Write("acme.test/star.json", Read("acme.test/star.json").Replace("class Star;", "class Star; // new"));
        Assert.Contains("  update   Components/UI/@my-acme/Star/Star.cs", Run("diff").Output);
        Assert.Contains("+class Star; // new", Run("diff", "@my-acme/star").Output);
        Assert.Equal(0, Run("add", "@my-acme/star").ExitCode);
        Assert.EndsWith("// new\n", Read("Components/UI/@my-acme/Star/Star.cs"));

        // Its removal works without the registry.
        Directory.Delete(Full("acme.test"), recursive: true);
        Assert.Contains("was not compared", Run("diff").Output);
        Assert.Contains("used by @my-acme/rating", Run("remove", "button").Error);
        Assert.Contains("used by @my-acme/rating", Run("remove", "@my-acme/star").Error);
        Assert.Equal(1, Run("registry", "remove", "my-acme").ExitCode);
        Assert.Equal(0, Run("remove", "@my-acme/rating", "@my-acme/star").ExitCode);
        Assert.Equal(0, Run("registry", "remove", "my-acme").ExitCode);
        Assert.Null(KitState.Load(app)!.Registries);
    }

    [Theory]
    [InlineData("\"Rating/Rating.cs\"", "\"../Rating.cs\"")]
    [InlineData("\"Rating/Rating.cs\"", "\"Rating/../../Rating.cs\"")]
    [InlineData("\"Rating/Rating.cs\"", "\"C:/Rating.cs\"")]
    [InlineData("\"Rating/Rating.cs\"", "\"Rating/Rating.targets\"")]
    [InlineData("\"Rating/Rating.cs\"", "\"Button/Button.cs\"")]
    [InlineData("\"Acme.Core\"", "\"Acme\\\" /><Import Project=\\\"x\"")]
    [InlineData("\"3.1.0\"", "\"3.1.0\\\" />\"")]
    [InlineData("\"star\"", "\"@other/star\"")]
    [InlineData("\"star\"", "\"star/../../x\"")]
    [InlineData("\"[0.23.0, 0.24.0)\"", "\"[0.50.0, 0.51.0)\"")]
    [InlineData("\"name\"", "\"nome\"")]
    public void A_component_from_elsewhere_cannot_reach_outside_its_folder(string good, string bad)
    {
        const string rating = """
            { "name": "rating", "title": "Rating", "description": "Stars", "version": "1.0.0", "namespace": "Acme.Kit",
              "nwUi": "[0.23.0, 0.24.0)", "dependencies": { "nuget": { "Acme.Core": "3.1.0" } }, "registryDependencies": ["star"],
              "files": [{ "path": "Rating/Rating.cs", "content": "namespace Acme.Kit;" }] }
            """;
        Assert.Contains(good, rating);
        Write("acme.test/index.json", """{ "items": [] }""");
        Write("acme.test/star.json", rating.Replace("ating", "tar").Replace("rtar", "star").Replace("Rtar", "Star").Replace("[\"star\"]", "[]"));
        Write("acme.test/rating.json", rating);
        Run("init");
        Run("registry", "add", "acme", "https://acme.test");
        Write("acme.test/rating.json", rating.Replace(good, bad));

        Mistakes_give_an_error_and_change_nothing("add", "@acme/rating");

        Write("acme.test/rating.json", rating);
        Assert.Equal(0, Run("add", "@acme/rating").ExitCode);
    }

    private static string Line(string output, string name) =>
        output.Split('\n').Single(l => l.StartsWith(name + " ", StringComparison.Ordinal));

    /// <summary>Runs in the app. The web is the app's folder: https://acme.test/x is acme.test/x.</summary>
    private (int ExitCode, string Output, string Error) Run(params string[] args) => RunWith(
        new(
            url => File.Exists(Full(url.Host + url.AbsolutePath)) ? Read(url.Host + url.AbsolutePath) : throw new HttpRequestException("404"),
            _ => throw new InvalidOperationException()),
        [.. args, "--project", app]);

    private static (int ExitCode, string Output, string Error) RunWith(Host host, params string[] args)
    {
        using var output = new StringWriter();
        using var error = new StringWriter();
        var exitCode = CommandLine.Run(args, output, error, host);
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
