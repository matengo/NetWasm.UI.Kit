using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace NwUi.Cli;

internal enum WriteResult
{
    Created,
    Updated,
    Unchanged,

    /// <summary>The app has changed the file (or had one of its own), so it was left alone.</summary>
    Kept,
}

/// <summary>
/// The app's nwui.json: where components go and the hash of every file the tool has written, so the app's own
/// changes are never overwritten by accident. Meant to be committed.
/// </summary>
internal sealed class KitState
{
    public const string FileName = "nwui.json";

    private static readonly JsonSerializerOptions Json = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        WriteIndented = true,
        NewLine = "\n",
    };

    /// <summary>The Kit version that last wrote files here.</summary>
    public string Version { get; set; } = "";

    public string Namespace { get; set; } = "";

    /// <summary>The components' folder, relative to the project, with forward slashes.</summary>
    public string Directory { get; set; } = "";

    /// <summary>The code of the theme in styles/theme.css, if the app has one.</summary>
    public string? Theme { get; set; }

    /// <summary>Third-party registries: the name after the @, and the address.</summary>
    public SortedDictionary<string, string>? Registries { get; set; }

    /// <summary>The third-party components the app has, and the components each uses.</summary>
    public SortedDictionary<string, string[]>? Components { get; set; }

    /// <summary>Written files (relative to the project, forward slashes) and the SHA-256 of what was written.</summary>
    public SortedDictionary<string, string> Files { get; set; } = new(StringComparer.Ordinal);

    public static KitState? Load(string projectDirectory)
    {
        var path = Path.Combine(projectDirectory, FileName);
        if (!File.Exists(path))
        {
            return null;
        }

        KitState? state;
        try
        {
            state = JsonSerializer.Deserialize<KitState>(File.ReadAllText(path), Json);
        }
        catch (JsonException e)
        {
            throw new CliException($"{path} is not valid: {e.Message}");
        }

        return state is { Namespace.Length: > 0, Directory.Length: > 0, Files: not null }
            ? state
            : throw new CliException($"{path} is not valid: it needs \"namespace\", \"directory\" and \"files\".");
    }

    public void Save(string projectDirectory) =>
        File.WriteAllText(Path.Combine(projectDirectory, FileName), JsonSerializer.Serialize(this, Json) + "\n");

    /// <summary>Whether the file is still exactly what the tool wrote.</summary>
    public bool IsUntouched(string projectDirectory, string file)
    {
        var path = Path.Combine(projectDirectory, file);
        return File.Exists(path) && Files.TryGetValue(file, out var hash) && Hash(File.ReadAllText(path)) == hash;
    }

    /// <summary>Whether this is what the tool last wrote to the file.</summary>
    public bool Wrote(string file, string content) => Files.TryGetValue(file, out var hash) && Hash(content) == hash;

    public WriteResult Write(string projectDirectory, string file, string content, bool overwrite)
    {
        var path = Path.Combine(projectDirectory, file);
        var hash = Hash(content);
        var exists = File.Exists(path);
        if (exists && Hash(File.ReadAllText(path)) == hash)
        {
            Files[file] = hash;
            return WriteResult.Unchanged;
        }

        if (exists && !overwrite && !IsUntouched(projectDirectory, file))
        {
            return WriteResult.Kept;
        }

        System.IO.Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, content);
        Files[file] = hash;
        return exists ? WriteResult.Updated : WriteResult.Created;
    }

    /// <summary>Line endings do not count: git may convert them.</summary>
    private static string Hash(string text) =>
        Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(text.Replace("\r\n", "\n"))));
}
