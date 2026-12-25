using System;
using System.Collections.Generic;
using System.Text;

namespace NwUi.Kit;

/// <summary>An axis from <see cref="Low"/> to <see cref="High"/> with even numbers in between.</summary>
internal sealed class ChartScale
{
    private ChartScale(double low, double high, double[] ticks)
    {
        Low = low;
        High = high;
        Ticks = ticks;
    }

    public double Low { get; }

    public double High { get; }

    public double[] Ticks { get; }

    /// <summary>How far along the axis a value is, from 0 to 1.</summary>
    public double At(double value) => Math.Clamp((value - Low) / (High - Low), 0, 1);

    public static ChartScale Of(double low, double high, int steps, bool whole)
    {
        if (!(high > low))
        {
            high = low + 1;
        }

        var raw = (high - low) / Math.Max(1, steps);
        var magnitude = Math.Pow(10, Math.Floor(Math.Log10(raw)));
        var part = raw / magnitude;
        var step = magnitude * (part <= 1.0001 ? 1 : part <= 2.0001 ? 2 : part <= 2.5001 ? 2.5 : part <= 5.0001 ? 5 : 10);
        if (whole && step != Math.Floor(step))
        {
            step = Math.Ceiling(step);
        }

        var first = Math.Floor(low / step + 1e-9);
        var last = Math.Ceiling(high / step - 1e-9);
        var ticks = new double[(int)(last - first) + 1];
        for (var i = 0; i < ticks.Length; i++)
        {
            ticks[i] = (first + i) * step;
        }

        return new ChartScale(first * step, last * step, ticks);
    }
}

/// <summary>What the charts share: numbers as text, colours and SVG paths.</summary>
internal static class ChartMath
{
    // Text at 12 px, on average. Close enough to make room for a label without measuring it.
    private const double CharacterWidth = 6.8;

    public static string Color(string? own, int index) => own ?? (index % 5) switch
    {
        0 => "var(--chart-1)",
        1 => "var(--chart-2)",
        2 => "var(--chart-3)",
        3 => "var(--chart-4)",
        _ => "var(--chart-5)",
    };

    public static double TextWidth(string text) => text.Length * CharacterWidth;

    /// <summary>The numbers from 0 up to <paramref name="count"/>, to draw as many of something.</summary>
    public static IReadOnlyList<int> Upto(int count)
    {
        var result = new int[Math.Max(0, count)];
        for (var i = 0; i < result.Length; i++)
        {
            result[i] = i;
        }

        return result;
    }

    /// <summary>A number with at most two decimals, the same in every culture.</summary>
    public static string Number(double value)
    {
        if (double.IsNaN(value) || double.IsInfinity(value))
        {
            return "–";
        }

        var size = Math.Abs(value);
        var hundredths = size < 1e15;
        var scaled = (long)Math.Round(hundredths ? size * 100 : size);
        var whole = hundredths ? scaled / 100 : scaled;
        var rest = hundredths ? (int)(scaled % 100) : 0;
        var text = whole.ToString();
        if (rest > 0)
        {
            text += rest % 10 == 0 ? "." + (rest / 10).ToString() : rest < 10 ? ".0" + rest.ToString() : "." + rest.ToString();
        }

        return value < 0 && scaled > 0 ? "-" + text : text;
    }

    public static string Label(string text, double width)
    {
        var fits = (int)(width / CharacterWidth);
        return text.Length <= fits || fits < 2 ? text : text.Substring(0, fits - 1) + "…";
    }

    public static StringBuilder Move(this StringBuilder path, double x, double y) => path.Append('M').Pair(x, y);

    public static StringBuilder Line(this StringBuilder path, double x, double y) => path.Append('L').Pair(x, y);

    public static StringBuilder Pair(this StringBuilder path, double x, double y) =>
        path.Append(Number(x)).Append(' ').Append(Number(y)).Append(' ');

    public static StringBuilder Arc(this StringBuilder path, double radius, bool large, bool clockwise, double x, double y) =>
        path.Append('A').Pair(radius, radius).Append(large ? "0 1 " : "0 0 ").Append(clockwise ? "1 " : "0 ").Pair(x, y);

    /// <summary>A circle as a path, so that one element can hold many.</summary>
    public static void Circle(this StringBuilder path, double x, double y, double radius) =>
        path.Move(x - radius, y).Arc(radius, true, true, x + radius, y).Arc(radius, true, true, x - radius, y).Append('Z');

    /// <summary>Continues a path through points, from the first, which the path is already at.</summary>
    public static void Through(this StringBuilder path, IReadOnlyList<(double X, double Y)> points, ChartCurve curve)
    {
        if (curve == ChartCurve.Smooth && points.Count > 2)
        {
            Smooth(path, points);
            return;
        }

        for (var i = 1; i < points.Count; i++)
        {
            var (x, y) = points[i];
            if (curve == ChartCurve.Step)
            {
                var middle = (points[i - 1].X + x) / 2;
                path.Line(middle, points[i - 1].Y).Line(middle, y);
            }

            path.Line(x, y);
        }
    }

    // Monotone cubic interpolation (Fritsch and Carlson): never higher or lower than the values it goes between.
    private static void Smooth(StringBuilder path, IReadOnlyList<(double X, double Y)> points)
    {
        var last = points.Count - 1;
        var slopes = new double[last];
        for (var i = 0; i < last; i++)
        {
            slopes[i] = (points[i + 1].Y - points[i].Y) / (points[i + 1].X - points[i].X);
        }

        var tangents = new double[last + 1];
        tangents[0] = slopes[0];
        tangents[last] = slopes[last - 1];
        for (var i = 1; i < last; i++)
        {
            tangents[i] = slopes[i - 1] * slopes[i] <= 0 ? 0 : (slopes[i - 1] + slopes[i]) / 2;
        }

        for (var i = 0; i < last; i++)
        {
            if (slopes[i] == 0)
            {
                tangents[i] = 0;
                tangents[i + 1] = 0;
                continue;
            }

            var a = tangents[i] / slopes[i];
            var b = tangents[i + 1] / slopes[i];
            var length = Math.Sqrt(a * a + b * b);
            if (length > 3)
            {
                tangents[i] = 3 * a / length * slopes[i];
                tangents[i + 1] = 3 * b / length * slopes[i];
            }
        }

        for (var i = 0; i < last; i++)
        {
            var third = (points[i + 1].X - points[i].X) / 3;
            path.Append('C')
                .Pair(points[i].X + third, points[i].Y + tangents[i] * third)
                .Pair(points[i + 1].X - third, points[i + 1].Y - tangents[i + 1] * third)
                .Pair(points[i + 1].X, points[i + 1].Y);
        }
    }

    /// <summary>A point on a circle. The angle is in turns, clockwise from the top.</summary>
    public static (double X, double Y) OnCircle(double x, double y, double radius, double turns)
    {
        var angle = turns * 2 * Math.PI;
        return (x + radius * Math.Sin(angle), y - radius * Math.Cos(angle));
    }

    /// <summary>The angle of a point seen from the middle, in turns from 0 to 1, clockwise from the top.</summary>
    public static double Turns(double x, double y)
    {
        var turns = Math.Atan2(x, -y) / (2 * Math.PI);
        return turns < 0 ? turns + 1 : turns;
    }
}
