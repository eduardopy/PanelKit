namespace PanelKit.Text;

/// <summary>
/// Word wrapping and truncation against any font. Pass a function that measures a string's width,
/// such as <c>s => font.MeasureString(s).X</c>, so the same code serves SpriteFont, FontStashSharp,
/// or a fixed-width fake in tests.
/// </summary>
public static class TextFlow
{
    /// <summary>The marker <see cref="Fit"/> appends to a cut string.</summary>
    public const string FitMarker = "..";

    /// <summary>The marker <see cref="Limit"/> appends to the last line when lines were dropped.</summary>
    public const string MoreMarker = " ...";

    /// <summary>
    /// Wraps <paramref name="text"/> into lines no wider than <paramref name="width"/>.
    /// Newlines start new lines, empty paragraphs become empty lines, runs of spaces collapse,
    /// and a word too long for one line is broken across lines.
    /// </summary>
    public static List<string> Wrap(string? text, float width, Func<string, float> measure)
    {
        var lines = new List<string>();
        if (string.IsNullOrWhiteSpace(text) || width <= 0) return lines;
        foreach (string paragraph in text.Replace("\r", "").Split('\n'))
        {
            string line = "";
            foreach (string token in paragraph.Split(' ', StringSplitOptions.RemoveEmptyEntries))
            {
                string word = token;
                if (line.Length > 0 && measure(line + " " + word) > width)
                {
                    lines.Add(line);
                    line = "";
                }
                if (line.Length == 0)
                {
                    while (word.Length > 1 && measure(word) > width)
                    {
                        int take = LongestFittingPrefix(word, width, measure, minimum: 1);
                        lines.Add(word[..take]);
                        word = word[take..];
                    }
                }
                line = line.Length == 0 ? word : line + " " + word;
            }
            lines.Add(line);
        }
        return lines;
    }

    /// <summary>Returns <paramref name="text"/> unchanged if it fits, or cut and ended with "..".</summary>
    public static string Fit(string text, float width, Func<string, float> measure)
    {
        if (measure(text) <= width) return text;
        int keep = LongestFittingPrefix(text, width, measure, minimum: 0, suffix: FitMarker);
        return keep == 0 ? (measure(FitMarker) <= width ? FitMarker : "") : text[..keep] + FitMarker;
    }

    /// <summary>
    /// Keeps at most <paramref name="maxLines"/> lines. When lines are dropped, the last kept line ends
    /// with " ..." (fitted to <paramref name="width"/>) so the reader can see the text goes on.
    /// </summary>
    public static List<string> Limit(IReadOnlyList<string> lines, int maxLines, float width, Func<string, float> measure)
    {
        var kept = new List<string>();
        int count = Math.Min(Math.Max(0, maxLines), lines.Count);
        for (int i = 0; i < count; i++)
        {
            kept.Add(i == count - 1 && lines.Count > count ? Fit(lines[i] + MoreMarker, width, measure) : lines[i]);
        }
        return kept;
    }

    /// <summary>Wrap, then <see cref="Limit"/>, in one call.</summary>
    public static List<string> WrapLimited(string? text, float width, int maxLines, Func<string, float> measure) =>
        Limit(Wrap(text, width, measure), maxLines, width, measure);

    // Text width only grows as characters are added, so a binary search finds the cut in
    // O(log n) measurements instead of one per character.
    private static int LongestFittingPrefix(string text, float width, Func<string, float> measure, int minimum, string suffix = "")
    {
        int low = minimum, high = text.Length - 1;
        while (low < high)
        {
            int mid = (low + high + 1) / 2;
            if (measure(text[..mid] + suffix) <= width) low = mid;
            else high = mid - 1;
        }
        return low;
    }
}
