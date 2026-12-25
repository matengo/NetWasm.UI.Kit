using System.Collections.Generic;
using NwUi.Themes;

namespace NwUi.Kit.Showcase.Shared;

/// <summary>
/// The examples' source, the components' parameters and the ready-made themes. tools/NwUi.Kit.SiteData generates the other half from the
/// pages and the Kit's source on every build, so the site cannot drift from the code.
/// </summary>
internal static partial class ShowcaseData;

/// <summary>What a component folder contains.</summary>
internal sealed class ComponentInfo(string title, string description, IReadOnlyList<ApiPart> parts)
{
    public string Title => title;

    public string Description => description;

    public IReadOnlyList<ApiPart> Parts => parts;
}

/// <summary>A ready-made theme from the repository's themes folder.</summary>
internal sealed class ThemeInfo(string title, string author, string description, Theme theme)
{
    public string Title => title;

    public string Author => author;

    public string Description => description;

    public Theme Theme => theme;
}

/// <summary>One tag, such as DialogTrigger.</summary>
internal sealed class ApiPart(string name, string summary, IReadOnlyList<ApiParameter> parameters)
{
    public string Name => name;

    public string Summary => summary;

    public IReadOnlyList<ApiParameter> Parameters => parameters;
}

internal sealed class ApiParameter(string name, string type, string defaultValue, string summary)
{
    public string Name => name;

    public string Type => type;

    public string Default => defaultValue;

    public string Summary => summary;
}