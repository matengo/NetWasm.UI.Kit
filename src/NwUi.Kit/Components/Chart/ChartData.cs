using System.Collections.Generic;

namespace NwUi.Kit;

/// <summary>How a series is drawn in a <see cref="Chart"/>.</summary>
public enum ChartType
{
    /// <summary>A line through the values.</summary>
    Line,

    /// <summary>A line with the area under it filled.</summary>
    Area,

    /// <summary>A bar for every value.</summary>
    Bar,
}

/// <summary>How a line goes from one value to the next.</summary>
public enum ChartCurve
{
    /// <summary>Smoothly, without going above or below the values.</summary>
    Smooth,

    /// <summary>Straight.</summary>
    Straight,

    /// <summary>In steps, half-way between the values.</summary>
    Step,
}

/// <summary>A row of values in a <see cref="Chart"/> or a <see cref="RadarChart"/>, one for every label.</summary>
/// <param name="name">What the values are, for the legend, the tooltip and screen readers.</param>
/// <param name="values">The values. <see cref="double.NaN"/> where there is none.</param>
public sealed class ChartSeries(string name, IReadOnlyList<double> values)
{
    /// <summary>What the values are.</summary>
    public string Name => name;

    /// <summary>The values, one for every label.</summary>
    public IReadOnlyList<double> Values => values;

    /// <summary>How to draw this series when it is not as the rest of the chart, for example a line over bars.</summary>
    public ChartType? Type { get; set; }

    /// <summary>A CSS colour such as <c>var(--primary)</c>. Null takes the next of the theme's chart colours.</summary>
    public string? Color { get; set; }

    internal double At(int index) => index < values.Count ? values[index] : double.NaN;
}

/// <summary>A part of a <see cref="PieChart"/>, or a ring of a <see cref="RadialChart"/>.</summary>
/// <param name="name">What it is, for the legend, the tooltip and screen readers.</param>
/// <param name="value">Its size, 0 or more.</param>
public sealed class ChartSlice(string name, double value)
{
    /// <summary>What it is.</summary>
    public string Name => name;

    /// <summary>Its size.</summary>
    public double Value => value;

    /// <summary>A CSS colour such as <c>var(--primary)</c>. Null takes the next of the theme's chart colours.</summary>
    public string? Color { get; set; }
}

/// <summary>A point in a <see cref="ScatterChart"/>.</summary>
/// <param name="x">Where it is across.</param>
/// <param name="y">How high up it is.</param>
/// <param name="name">What the point is, as the tooltip's heading.</param>
/// <param name="size">Its radius in pixels.</param>
public sealed class ChartPoint(double x, double y, string? name = null, double size = 4)
{
    /// <summary>Where it is across.</summary>
    public double X => x;

    /// <summary>How high up it is.</summary>
    public double Y => y;

    /// <summary>What the point is.</summary>
    public string? Name => name;

    /// <summary>Its radius in pixels.</summary>
    public double Size => size;
}

/// <summary>Points that belong together in a <see cref="ScatterChart"/>.</summary>
/// <param name="name">What the points are, for the legend, the tooltip and screen readers.</param>
/// <param name="points">The points, in any order.</param>
public sealed class ChartPoints(string name, IReadOnlyList<ChartPoint> points)
{
    /// <summary>What the points are.</summary>
    public string Name => name;

    /// <summary>The points.</summary>
    public IReadOnlyList<ChartPoint> Points => points;

    /// <summary>A CSS colour such as <c>var(--primary)</c>. Null takes the next of the theme's chart colours.</summary>
    public string? Color { get; set; }
}
