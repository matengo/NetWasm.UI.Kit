using System.Text.Json;
using System.Text.RegularExpressions;
using System.Xml;
using System.Xml.Linq;

namespace NwUi.Cli;

/// <summary>The app's project file: what it references, and adding references without disturbing the rest of it.</summary>
internal sealed class AppProject
{
    /// <summary>Packages that bring NwUi along, and share its version.</summary>
    private static readonly string[] NwUiPackages = ["NwUi", "NwUi.Browser", "NwUi.Server"];

    private readonly string? centralVersions;

    private AppProject(string path)
    {
        FilePath = path;
        Directory = Path.GetDirectoryName(path)!;
        centralVersions = FindCentralVersions(Directory);
    }

    public string FilePath { get; }

    public string Directory { get; }

    public string RootNamespace
    {
        get
        {
            var declared = Load(FilePath).Descendants().FirstOrDefault(e => e.Name.LocalName == "RootNamespace")?.Value.Trim();
            return !string.IsNullOrEmpty(declared) && !declared.Contains('$')
                ? declared
                : Regex.Replace(Path.GetFileNameWithoutExtension(FilePath), @"[^\w.]", "_");
        }
    }

    /// <summary>Whether NwUi.Tailwind is there, as a package or imported from a clone.</summary>
    public bool ReferencesTailwind =>
        References("NwUi.Tailwind") || File.ReadAllText(FilePath).Contains("NwUi.Tailwind.targets", StringComparison.OrdinalIgnoreCase);

    /// <summary>The NwUi version the app uses, or null when it cannot be told without restoring.</summary>
    public string? NwUiVersion
    {
        get
        {
            foreach (var package in NwUiPackages)
            {
                var version = Elements(FilePath, "PackageReference", package).Select(VersionOf).FirstOrDefault(v => v is not null)
                    ?? (centralVersions is null ? null : Elements(centralVersions, "PackageVersion", package).Select(VersionOf).FirstOrDefault(v => v is not null));
                if (version is not null && Regex.IsMatch(version, @"^\d+(\.\d+)+[\w.-]*$"))
                {
                    return version;
                }
            }

            return RestoredNwUiVersion();
        }
    }

    /// <summary>Opens a project file, or the only project in a folder.</summary>
    public static AppProject Open(string? path)
    {
        path = Path.GetFullPath(path ?? ".");
        if (File.Exists(path))
        {
            return new(path);
        }

        if (!System.IO.Directory.Exists(path))
        {
            throw new CliException($"{path} does not exist.");
        }

        var projects = System.IO.Directory.GetFiles(path, "*.csproj");
        return projects.Length switch
        {
            1 => new(projects[0]),
            0 => throw new CliException($"No .csproj in {path}. Run nwui in your app's folder, or pass --project <path>."),
            _ => throw new CliException($"Several .csproj files in {path}. Pass --project <path>."),
        };
    }

    public bool References(string package) => Elements(FilePath, "PackageReference", package).Any();

    /// <summary>Fails when the app's NwUi version is one the components are not written for.</summary>
    public void CheckNwUi(string range, string? component = null)
    {
        if (!NwUiPackages.Any(References))
        {
            throw new CliException($"{Path.GetFileName(FilePath)} does not reference NwUi. Create an app with: dotnet new netwasm-ui");
        }

        var supported = Regex.Match(range, @"^\[(\d+\.\d+)\.");
        if (supported.Success && NwUiVersion is { } version && Regex.Match(version, @"^\d+\.\d+").Value != supported.Groups[1].Value)
        {
            throw new CliException(component is not null
                ? $"The app uses NwUi {version}, but {component} is for NwUi {supported.Groups[1].Value}."
                : $"The app uses NwUi {version}, but this version of nwui has components for NwUi {supported.Groups[1].Value}. " +
                "Update the older of the two (nwui: dotnet tool update NwUi.Cli).");
        }
    }

    /// <summary>Adds a package reference unless it is there. Returns whether it was added.</summary>
    public bool AddPackage(string id, string version, bool privateAssets = false)
    {
        if (References(id))
        {
            return false;
        }

        var assets = privateAssets ? " PrivateAssets=\"all\"" : "";
        if (centralVersions is null)
        {
            Insert(FilePath, "PackageReference", $"<PackageReference Include=\"{id}\" Version=\"{version}\"{assets} />");
            return true;
        }

        Insert(FilePath, "PackageReference", $"<PackageReference Include=\"{id}\"{assets} />");
        if (!Elements(centralVersions, "PackageVersion", id).Any())
        {
            Insert(centralVersions, "PackageVersion", $"<PackageVersion Include=\"{id}\" Version=\"{version}\" />");
        }

        return true;
    }

    /// <summary>
    /// Inserts the line after the last unconditional element of its kind, as text: comments and formatting stay
    /// as they were.
    /// </summary>
    private static void Insert(string file, string kind, string line)
    {
        var text = File.ReadAllText(file);
        var newline = text.Contains("\r\n", StringComparison.Ordinal) ? "\r\n" : "\n";
        var last = Load(file).Descendants().LastOrDefault(e =>
            e.Name.LocalName == kind && e.AncestorsAndSelf().All(a => a.Attribute("Condition") is null));
        if (last is not null)
        {
            var start = PositionOf(text, last);
            var indent = Regex.Match(text[(text.LastIndexOf('\n', start) + 1)..], @"^[ \t]*").Value;
            var close = last.IsEmpty ? "/>" : $"</{kind}>";
            text = text.Insert(text.IndexOf(close, start, StringComparison.Ordinal) + close.Length, newline + indent + line);
        }
        else
        {
            text = text.Insert(
                text.LastIndexOf("</Project>", StringComparison.Ordinal),
                $"  <ItemGroup>{newline}    {line}{newline}  </ItemGroup>{newline}");
        }

        File.WriteAllText(file, text);
    }

    private static int PositionOf(string text, XElement element)
    {
        var info = (IXmlLineInfo)element;
        var position = 0;
        for (var line = 1; line < info.LineNumber; line++)
        {
            position = text.IndexOf('\n', position) + 1;
        }

        return position + info.LinePosition - 2; // LinePosition is 1-based and points after '<'.
    }

    private static IEnumerable<XElement> Elements(string file, string kind, string id) =>
        Load(file).Descendants().Where(e =>
            e.Name.LocalName == kind && string.Equals((string?)e.Attribute("Include"), id, StringComparison.OrdinalIgnoreCase));

    private static string? VersionOf(XElement element) =>
        ((string?)element.Attribute("Version") ?? (string?)element.Attribute("VersionOverride")
            ?? element.Elements().FirstOrDefault(e => e.Name.LocalName == "Version")?.Value)?.Trim();

    private static XDocument Load(string file)
    {
        try
        {
            return XDocument.Load(file, LoadOptions.SetLineInfo);
        }
        catch (XmlException e)
        {
            throw new CliException($"{file} is not valid XML: {e.Message}");
        }
    }

    private string? RestoredNwUiVersion()
    {
        var assets = Path.Combine(Directory, "obj", "project.assets.json");
        if (!File.Exists(assets))
        {
            return null;
        }

        using var document = JsonDocument.Parse(File.ReadAllText(assets));
        return document.RootElement.TryGetProperty("libraries", out var libraries)
            ? libraries.EnumerateObject().Select(l => l.Name).FirstOrDefault(n => n.StartsWith("NwUi/", StringComparison.OrdinalIgnoreCase))?["NwUi/".Length..]
            : null;
    }

    private static string? FindCentralVersions(string directory)
    {
        for (var dir = new DirectoryInfo(directory); dir is not null; dir = dir.Parent)
        {
            var file = Path.Combine(dir.FullName, "Directory.Packages.props");
            if (File.Exists(file))
            {
                var enabled = Load(file).Descendants().FirstOrDefault(e => e.Name.LocalName == "ManagePackageVersionsCentrally")?.Value.Trim();
                return string.Equals(enabled, "true", StringComparison.OrdinalIgnoreCase) ? file : null;
            }
        }

        return null;
    }
}
