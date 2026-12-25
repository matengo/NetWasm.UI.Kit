namespace NwUi.Icons;

/// <summary>An icon's drawing: one SVG path on a 24 x 24 grid, drawn with a stroke. Show it with <see cref="Icon"/>.</summary>
public readonly struct IconData
{
    /// <summary>Makes an icon of your own from the <c>d</c> of an SVG path.</summary>
    public IconData(string path) => Path = path;

    /// <summary>The <c>d</c> of the SVG path.</summary>
    public string Path { get; }
}
