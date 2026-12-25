using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using System.Runtime.InteropServices;
using System.Text;
using Microsoft.Playwright;

namespace NwUi.Kit.E2E;

/// <summary>
/// Publishes and serves the showcase with nwui-dev (once per test run) and launches the browser named by
/// <c>E2E_BROWSER</c> (default Chromium). Set <c>KIT_E2E_URL</c> (e.g. http://localhost:8765) to test an already
/// running server instead, <c>KIT_E2E_APP</c> to serve the app in another folder (tests/smoke-test.ps1), and <c>KIT_E2E_RELEASE=1</c> to serve a Release build.
/// </summary>
public sealed class ShowcaseFixture : IAsyncLifetime
{
    private static readonly TimeSpan StartupTimeout = TimeSpan.FromMinutes(10);
    private readonly StringBuilder log = new();
    private Process? server;
    private IPlaywright? playwright;

    public string BaseUrl { get; private set; } = string.Empty;

    public IBrowser Browser { get; private set; } = null!;

    /// <summary>The Playwright browser to run in: <c>E2E_BROWSER</c> = chromium (default), firefox or webkit.</summary>
    public static string BrowserName =>
        Environment.GetEnvironmentVariable("E2E_BROWSER") is { Length: > 0 } name ? name : "chromium";

    /// <summary>
    /// The browser channel: <c>E2E_CHANNEL</c> = chrome, msedge or chromium (Playwright's own). For Chromium on Windows
    /// ARM64 it defaults to an installed Chrome, else Edge: Playwright's Chromium there is an x64 build that runs
    /// emulated and is slow.
    /// </summary>
    private static string? Channel
    {
        get
        {
            var channel = Environment.GetEnvironmentVariable("E2E_CHANNEL") is { Length: > 0 } c ? c : null;
            if (channel is null && BrowserName == "chromium" && OperatingSystem.IsWindows()
                && RuntimeInformation.OSArchitecture == Architecture.Arm64)
            {
                var chromeInstalled = new[] { Environment.SpecialFolder.ProgramFiles, Environment.SpecialFolder.LocalApplicationData }
                    .Any(f => File.Exists(Path.Combine(Environment.GetFolderPath(f), "Google", "Chrome", "Application", "chrome.exe")));
                channel = chromeInstalled ? "chrome" : "msedge";
            }

            return channel == "chromium" ? null : channel;
        }
    }

    public async Task InitializeAsync()
    {
        var external = Environment.GetEnvironmentVariable("KIT_E2E_URL");
        BaseUrl = string.IsNullOrEmpty(external) ? await StartServerAsync() : external.TrimEnd('/');

        playwright = await Playwright.CreateAsync();
        try
        {
            Browser = await playwright[BrowserName].LaunchAsync(new()
            {
                Headless = Environment.GetEnvironmentVariable("HEADED") != "1",
                Channel = Channel,
            });
        }
        catch (PlaywrightException ex)
        {
            throw new InvalidOperationException(
                $"{BrowserName} for Playwright is not installed. Run: pwsh tests/NwUi.Kit.E2E/bin/Debug/net10.0/playwright.ps1 install {BrowserName}",
                ex);
        }
    }

    public async Task DisposeAsync()
    {
        if (Browser is not null)
        {
            await Browser.DisposeAsync();
        }

        playwright?.Dispose();
        if (server is { HasExited: false })
        {
            server.Kill(entireProcessTree: true);
            await server.WaitForExitAsync();
        }

        server?.Dispose();
    }

    private async Task<string> StartServerAsync()
    {
        var app = InstalledAppTests.AppDirectory ?? Path.Combine(FindRepoRoot(), "showcase", "NwUi.Kit.Showcase");
        await RunAsync(app, "tool", "restore");

        var port = FreePort();
        var args = new List<string> { "tool", "run", "nwui-dev", "--", "--port", port.ToString(), "--no-watch" };
        if (Environment.GetEnvironmentVariable("KIT_E2E_RELEASE") == "1")
        {
            args.Add("--release");
        }

        var ready = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        server = new Process { StartInfo = StartInfo(app, args), EnableRaisingEvents = true };
        server.OutputDataReceived += (_, e) => OnLine(e.Data, ready);
        server.ErrorDataReceived += (_, e) => OnLine(e.Data, ready);
        server.Exited += (_, _) => ready.TrySetException(new InvalidOperationException($"nwui-dev exited ({server.ExitCode}).\n{Log()}"));
        server.Start();
        server.BeginOutputReadLine();
        server.BeginErrorReadLine();

        if (await Task.WhenAny(ready.Task, Task.Delay(StartupTimeout)) != ready.Task)
        {
            throw new TimeoutException($"nwui-dev did not start within {StartupTimeout}.\n{Log()}");
        }

        await ready.Task;
        return $"http://localhost:{port}";
    }

    private static async Task RunAsync(string dir, params string[] args)
    {
        using var p = Process.Start(StartInfo(dir, args))!;
        var output = p.StandardOutput.ReadToEndAsync();
        var error = p.StandardError.ReadToEndAsync();
        await p.WaitForExitAsync();
        if (p.ExitCode != 0)
        {
            throw new InvalidOperationException($"dotnet {string.Join(' ', args)} failed ({p.ExitCode}).\n{await output}{await error}");
        }
    }

    private static ProcessStartInfo StartInfo(string dir, IEnumerable<string> args)
    {
        var psi = new ProcessStartInfo("dotnet")
        {
            WorkingDirectory = dir,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
        };
        foreach (var a in args)
        {
            psi.ArgumentList.Add(a);
        }

        return psi;
    }

    private void OnLine(string? line, TaskCompletionSource ready)
    {
        if (line is null)
        {
            return;
        }

        lock (log)
        {
            log.AppendLine(line);
        }

        if (line.StartsWith("Listening:", StringComparison.Ordinal))
        {
            ready.TrySetResult();
        }
    }

    private string Log()
    {
        lock (log)
        {
            return log.ToString();
        }
    }

    private static int FreePort()
    {
        using var l = new TcpListener(IPAddress.Loopback, 0);
        l.Start();
        return ((IPEndPoint)l.LocalEndpoint).Port;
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

        throw new InvalidOperationException("Could not find NetWasm.UI.Kit.slnx above " + AppContext.BaseDirectory);
    }
}

[CollectionDefinition(Name)]
public sealed class ShowcaseCollection : ICollectionFixture<ShowcaseFixture>
{
    public const string Name = "showcase";
}

/// <summary>Base class: a fresh browser context per test, failing the test on any console or page error.</summary>
[Collection(ShowcaseCollection.Name)]
public abstract class PageTest : IAsyncLifetime
{
    private readonly List<string> errors = [];
    private IBrowserContext context = null!;

    protected PageTest(ShowcaseFixture app) => App = app;

    protected ShowcaseFixture App { get; }

    protected IPage Page { get; private set; } = null!;

    public async Task InitializeAsync()
    {
        context = await App.Browser.NewContextAsync(new() { BaseURL = App.BaseUrl });
        context.SetDefaultTimeout(15_000);
        Page = await context.NewPageAsync();
        Page.Console += (_, m) =>
        {
            // Chrome and Edge request /favicon.ico in apps without an icon (tests/smoke-test.ps1).
            if (m.Type == "error" && !m.Location.Contains("/favicon.ico", StringComparison.Ordinal))
            {
                errors.Add("console: " + m.Text + " (" + m.Location + ")");
            }
        };
        Page.PageError += (_, e) =>
        {
            // WebKit's note that a resize caused another one, delivered in the next frame. Nothing is wrong.
            if (!e.Contains("ResizeObserver loop completed", StringComparison.Ordinal))
            {
                errors.Add("pageerror: " + e);
            }
        };
    }

    public async Task DisposeAsync()
    {
        await context.DisposeAsync();
        Assert.True(errors.Count == 0, "Browser errors:\n" + string.Join("\n", errors));
    }

    /// <summary>Navigates and waits until the Wasm app has rendered the sidebar.</summary>
    protected async Task OpenAsync(string path)
    {
        await Page.GotoAsync(path);
        await Page.Locator("nav[aria-label=Components] a").First.WaitForAsync();
    }
}
