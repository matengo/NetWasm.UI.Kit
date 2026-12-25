using System.ComponentModel;
using System.Diagnostics;

namespace NwUi.Cli;

/// <summary>What the commands need from outside the app's folder. Tests bring their own.</summary>
/// <param name="Fetch">Gets the text at an address.</param>
/// <param name="Dotnet">Runs dotnet with the arguments and returns the exit code.</param>
internal sealed record Host(Func<Uri, string> Fetch, Func<IReadOnlyList<string>, int> Dotnet)
{
    public static Host Default { get; } = new(Download, RunDotnet);

    private static string Download(Uri url)
    {
        using var client = new HttpClient
        {
            MaxResponseContentBufferSize = 2 * 1024 * 1024,
            Timeout = TimeSpan.FromSeconds(30),
        };
        return client.GetStringAsync(url).GetAwaiter().GetResult();
    }

    private static int RunDotnet(IReadOnlyList<string> arguments)
    {
        try
        {
            // The dotnet that runs this tool, when it says which.
            var dotnet = Environment.GetEnvironmentVariable("DOTNET_HOST_PATH");
            using var process = Process.Start(new ProcessStartInfo(string.IsNullOrEmpty(dotnet) ? "dotnet" : dotnet, arguments))!;
            process.WaitForExit();
            return process.ExitCode;
        }
        catch (Win32Exception e)
        {
            throw new CliException($"Could not run dotnet: {e.Message}");
        }
    }
}