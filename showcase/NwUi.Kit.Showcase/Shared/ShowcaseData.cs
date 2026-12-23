using System.Collections.Generic;

namespace NwUi.Kit.Showcase.Shared;

/// <summary>
/// The examples' source and the components' parameters. tools/NwUi.Kit.SiteData generates the other half from the
/// pages and the Kit's source on every build, so the site cannot drift from the code.
/// </summary>
internal static partial class ShowcaseData;

/// <summary>What a component folder contains.</summary>
internal sealed class ComponentInfo(string title, IReadOnlyList<ApiPart> parts)
{
    public string Title => title;

    public IReadOnlyList<ApiPart> Parts => parts;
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