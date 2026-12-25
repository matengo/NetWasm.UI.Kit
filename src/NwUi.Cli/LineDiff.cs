using System.Text;

namespace NwUi.Cli;

/// <summary>A unified diff between two texts, line by line.</summary>
internal static class LineDiff
{
    private const int Context = 3;

    /// <summary>The hunks, without a header; empty when the texts are the same.</summary>
    public static string Unified(string from, string to)
    {
        var lines = Compare(Split(from), Split(to));
        var result = new StringBuilder();
        for (var i = 0; i < lines.Count;)
        {
            var first = lines.FindIndex(i, l => l.Kind != ' ');
            if (first < 0)
            {
                break;
            }

            // The hunk goes on until there is room for the context of two between changes.
            var last = first;
            for (var j = first; j < lines.Count && j <= last + (2 * Context) + 1; j++)
            {
                last = lines[j].Kind == ' ' ? last : j;
            }

            var start = Math.Max(i, first - Context);
            var end = Math.Min(lines.Count, last + Context + 1);
            var hunk = lines[start..end];
            result.Append("@@ -").Append(Range('+')).Append(" +").Append(Range('-')).Append(" @@\n");
            foreach (var (kind, text) in hunk)
            {
                result.Append(kind).Append(text).Append('\n');
            }

            i = end;

            string Range(char other)
            {
                var count = hunk.Count(l => l.Kind != other);
                var line = lines.Take(start).Count(l => l.Kind != other) + (count == 0 ? 0 : 1);
                return count == 1 ? $"{line}" : $"{line},{count}";
            }
        }

        return result.ToString();
    }

    private static string[] Split(string text)
    {
        var lines = text.Replace("\r\n", "\n").Split('\n');
        return lines[^1].Length == 0 ? lines[..^1] : lines;
    }

    private static List<(char Kind, string Text)> Compare(string[] a, string[] b)
    {
        // common[i, j] is the length of the longest common subsequence of a[i..] and b[j..].
        var common = new int[a.Length + 1, b.Length + 1];
        for (var i = a.Length - 1; i >= 0; i--)
        {
            for (var j = b.Length - 1; j >= 0; j--)
            {
                common[i, j] = a[i] == b[j] ? common[i + 1, j + 1] + 1 : Math.Max(common[i + 1, j], common[i, j + 1]);
            }
        }

        var result = new List<(char, string)>();
        for (int i = 0, j = 0; i < a.Length || j < b.Length;)
        {
            if (i < a.Length && j < b.Length && a[i] == b[j])
            {
                result.Add((' ', a[i]));
                i++;
                j++;
            }
            else if (j == b.Length || (i < a.Length && common[i + 1, j] >= common[i, j + 1]))
            {
                result.Add(('-', a[i++]));
            }
            else
            {
                result.Add(('+', b[j++]));
            }
        }

        return result;
    }
}