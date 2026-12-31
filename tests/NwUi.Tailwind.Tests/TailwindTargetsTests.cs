using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;

namespace NwUi.Tailwind.Tests;

/// <summary>
/// Runs the NwUi.Tailwind targets on tests/fixtures/TailwindApp with dotnet msbuild. The tests share the
/// fixture's obj folder, so they run one at a time (one test class).
/// </summary>
public sealed class TailwindTargetsTests : IDisposable
{
    private static readonly string RepoRoot = FindRepoRoot();
    private static readonly string Fixture = Path.Combine(RepoRoot, "tests", "fixtures", "TailwindApp", "TailwindApp.csproj");
    private readonly string temp = Directory.CreateTempSubdirectory("nwui-tailwind-tests-").FullName;

    public void Dispose()
    {
        try { Directory.Delete(temp, recursive: true); } catch (IOException) { } catch (UnauthorizedAccessException) { }
    }

    [Fact]
    public void Build_finds_classes_in_nwui_cs_and_TailwindSource_folders()
    {
        var output = Path.Combine(temp, "app.css");

        var result = MsBuild("TailwindBuild", $"-p:TailwindOutputFile={output}");

        Assert.True(result.ExitCode == 0, result.Output);
        var css = File.ReadAllText(output);
        Assert.Contains("background-color: #123456", css); // Pages/HomePage.nwui
        Assert.Contains("font-size: 13.5px", css);          // Program.cs
        Assert.Contains("margin-top: 7.25px", css);         // ../TailwindLib, a TailwindSource item
        Assert.Contains("--color-fixture", css);            // styles/app.css
    }

    [Fact]
    public void Release_output_is_minified()
    {
        var output = Path.Combine(temp, "app.css");

        var result = MsBuild("TailwindBuild", $"-p:TailwindOutputFile={output}", "-p:TailwindMinify=true");

        Assert.True(result.ExitCode == 0, result.Output);
        Assert.DoesNotContain("\n  ", File.ReadAllText(output));
    }

    [Fact]
    public void A_download_with_the_wrong_hash_fails_and_is_deleted()
    {
        using var server = new FileServer(Encoding.UTF8.GetBytes("not the real tailwind"));
        var cache = Path.Combine(temp, "cache");

        var result = MsBuild("TailwindDownload",
            $"-p:TailwindDownloadBaseUrl={server.Url}",
            $"-p:TailwindCacheDir={cache}",
            "-p:TailwindVersion=9.9.9",
            $"-p:TailwindSha256={new string('0', 64)}");

        Assert.NotEqual(0, result.ExitCode);
        Assert.Contains("NWTW005", result.Output);
        Assert.Equal("/v9.9.9/tailwindcss-" + server.LastPlatform, server.LastPath);
        Assert.False(Directory.Exists(cache) && Directory.EnumerateFiles(cache, "*", SearchOption.AllDirectories).Any(),
            "Nothing should be cached after a hash mismatch.");
    }

    [Fact]
    public void A_verified_download_is_cached_and_not_downloaded_again()
    {
        var content = Encoding.UTF8.GetBytes("pretend tailwind");
        using var server = new FileServer(content);
        var cache = Path.Combine(temp, "cache");
        var args = new[]
        {
            $"-p:TailwindDownloadBaseUrl={server.Url}",
            $"-p:TailwindCacheDir={cache}",
            "-p:TailwindVersion=9.9.9",
            $"-p:TailwindSha256={Convert.ToHexStringLower(SHA256.HashData(content))}",
        };

        var first = MsBuild("TailwindDownload", args);
        var second = MsBuild("TailwindDownload", args);

        Assert.True(first.ExitCode == 0, first.Output);
        Assert.True(second.ExitCode == 0, second.Output);
        Assert.Equal(1, server.Requests);
        var exe = Directory.GetFiles(Path.Combine(cache, "9.9.9"), "tailwindcss-*").Single(f => !f.EndsWith(".verified", StringComparison.Ordinal));
        Assert.Equal(content, File.ReadAllBytes(exe));
    }

    [Fact]
    public void A_failed_copy_into_the_cache_is_not_marked_verified_and_the_download_is_used()
    {
        var (platform, script) = FakeCliScript();
        var content = Encoding.UTF8.GetBytes(script);
        using var server = new FileServer(content);
        var cache = Path.Combine(temp, "cache");
        var output = Path.Combine(temp, "app.css");
        // A folder where the CLI should go makes the copy fail, like a cached CLI that another build has open.
        Directory.CreateDirectory(Path.Combine(cache, "9.9.9", "tailwindcss-" + platform));

        var result = MsBuild("TailwindBuild",
            $"-p:TailwindDownloadBaseUrl={server.Url}",
            $"-p:TailwindCacheDir={cache}",
            "-p:TailwindVersion=9.9.9",
            $"-p:TailwindPlatform={platform}",
            $"-p:TailwindSha256={Convert.ToHexStringLower(SHA256.HashData(content))}",
            $"-p:TailwindOutputFile={output}");

        Assert.True(result.ExitCode == 0, result.Output);
        Assert.Contains("NWTW007", result.Output);
        Assert.Empty(Directory.GetFiles(Path.Combine(cache, "9.9.9"), "*.verified"));
        Assert.Contains("fake tailwind", File.ReadAllText(output));
    }

    [Fact]
    public void An_unknown_version_without_a_hash_fails()
    {
        var result = MsBuild("TailwindDownload", "-p:TailwindVersion=9.9.9");

        Assert.NotEqual(0, result.ExitCode);
        Assert.Contains("NWTW004", result.Output);
    }

    [Fact]
    public void TailwindExecutablePath_is_used_instead_of_a_download()
    {
        var output = Path.Combine(temp, "app.css");
        var cache = Path.Combine(temp, "cache");
        var fake = WriteFakeCli();

        var result = MsBuild("TailwindBuild",
            $"-p:TailwindExecutablePath={fake}",
            $"-p:TailwindCacheDir={cache}",
            $"-p:TailwindOutputFile={output}");

        Assert.True(result.ExitCode == 0, result.Output);
        Assert.Contains("fake tailwind", File.ReadAllText(output));
        Assert.False(Directory.Exists(cache));
    }

    [Fact]
    public void Publishing_only_changed_files_compiles_the_stylesheet_and_adds_it_to_the_site()
    {
        var output = Path.Combine(temp, "app.css");
        var siteFiles = Path.Combine(temp, "site-files.txt");
        // Stands in for NetWasm.UI's NetWasmUIPublishFiles, which runs the targets in this property and publishes the
        // NetWasmSiteFile items.
        var probe = Path.Combine(temp, "probe.targets");
        File.WriteAllText(probe, $"""
            <Project>
              <Target Name="PublishFilesProbe" DependsOnTargets="$(NetWasmUIPublishFilesDependsOn)">
                <WriteLinesToFile File="{siteFiles}" Lines="@(NetWasmSiteFile->'%(FullPath)|%(SitePath)')" Overwrite="true" />
              </Target>
            </Project>
            """);

        var result = MsBuild("PublishFilesProbe",
            $"-p:CustomAfterMicrosoftCommonTargets={probe}",
            $"-p:TailwindExecutablePath={WriteFakeCli()}",
            $"-p:TailwindOutputFile={output}");

        Assert.True(result.ExitCode == 0, result.Output);
        Assert.Contains("fake tailwind", File.ReadAllText(output));
        Assert.Contains(output + "|app.css", File.ReadAllLines(siteFiles));
    }

    [Fact]
    public void A_missing_input_stylesheet_is_reported()
    {
        var result = MsBuild("TailwindBuild", "-p:TailwindInputFile=styles\\missing.css", $"-p:TailwindOutputFile={Path.Combine(temp, "app.css")}");

        Assert.NotEqual(0, result.ExitCode);
        Assert.Contains("NWTW001", result.Output);
    }

    private string WriteFakeCli()
    {
        var (name, script) = FakeCliScript();
        var path = Path.Combine(temp, "fake-tailwind-" + name);
        File.WriteAllText(path, script);
        if (!OperatingSystem.IsWindows())
        {
            File.SetUnixFileMode(path, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
        }

        return path;
    }

    /// <summary>A stand-in CLI that writes a comment to the output file, and a file name it runs under.</summary>
    private static (string Name, string Script) FakeCliScript() =>
        // The targets call: <cli> --input <wrapper> --output <file> --cwd <dir> [--minify]
        OperatingSystem.IsWindows()
            ? ("fake.cmd", "@echo /* fake tailwind */> %4\r\n")
            : ("fake", "#!/bin/sh\necho '/* fake tailwind */' > \"$4\"\n");

    private static (int ExitCode, string Output) MsBuild(string target, params string[] properties)
    {
        var start = new ProcessStartInfo("dotnet")
        {
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            WorkingDirectory = Path.GetDirectoryName(Fixture)!,
        };
        foreach (var arg in new[] { "msbuild", Fixture, "-restore", "-t:" + target, "-nologo", "-v:m", "-nodeReuse:false" }.Concat(properties))
        {
            start.ArgumentList.Add(arg);
        }

        // The test host's MSBuild variables would point the child build at the wrong MSBuild.
        foreach (var name in start.Environment.Keys.Where(k => k.StartsWith("MSBuild", StringComparison.OrdinalIgnoreCase) || k.StartsWith("MSBUILD", StringComparison.Ordinal)).ToList())
        {
            start.Environment.Remove(name);
        }

        using var process = Process.Start(start)!;
        var stdout = process.StandardOutput.ReadToEndAsync();
        var stderr = process.StandardError.ReadToEndAsync();
        process.WaitForExit();
        return (process.ExitCode, stdout.Result + stderr.Result);
    }

    private static string FindRepoRoot()
    {
        for (var dir = new DirectoryInfo(AppContext.BaseDirectory); dir is not null; dir = dir.Parent)
        {
            if (File.Exists(Path.Combine(dir.FullName, "NetWasm.UI.Kit.slnx")))
            {
                return dir.FullName;
            }
        }

        throw new InvalidOperationException("NetWasm.UI.Kit.slnx not found above " + AppContext.BaseDirectory);
    }

    /// <summary>A one-file HTTP server on localhost, standing in for the GitHub release download.</summary>
    private sealed class FileServer : IDisposable
    {
        private readonly TcpListener listener = new(IPAddress.Loopback, 0);
        private readonly byte[] content;
        private readonly CancellationTokenSource stop = new();
        private int requests;

        public FileServer(byte[] content)
        {
            this.content = content;
            listener.Start();
            _ = Task.Run(ServeAsync);
        }

        public string Url => $"http://127.0.0.1:{((IPEndPoint)listener.LocalEndpoint).Port}";

        public int Requests => Volatile.Read(ref requests);

        public string? LastPath { get; private set; }

        public string? LastPlatform => LastPath?.Substring(LastPath.LastIndexOf("tailwindcss-", StringComparison.Ordinal) + "tailwindcss-".Length);

        public void Dispose()
        {
            stop.Cancel();
            listener.Stop();
        }

        private async Task ServeAsync()
        {
            while (!stop.IsCancellationRequested)
            {
                TcpClient client;
                try { client = await listener.AcceptTcpClientAsync(stop.Token); }
                catch (Exception) { return; }

                using (client)
                {
                    var stream = client.GetStream();
                    var reader = new StreamReader(stream, Encoding.ASCII, leaveOpen: true);
                    var requestLine = await reader.ReadLineAsync() ?? "";
                    while (!string.IsNullOrEmpty(await reader.ReadLineAsync()))
                    {
                    }

                    LastPath = requestLine.Split(' ').ElementAtOrDefault(1);
                    Interlocked.Increment(ref requests);
                    var header = Encoding.ASCII.GetBytes($"HTTP/1.1 200 OK\r\nContent-Type: application/octet-stream\r\nContent-Length: {content.Length}\r\nConnection: close\r\n\r\n");
                    await stream.WriteAsync(header);
                    await stream.WriteAsync(content);
                    await stream.FlushAsync();
                }
            }
        }
    }
}
