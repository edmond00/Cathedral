namespace Cathedral.Game;

/// <summary>Word wrapping for the character grid, shared by every panel.</summary>
public static class TextWrap
{
    /// <summary>
    /// <paramref name="text"/> in lines of at most <paramref name="width"/>, keeping its own line
    /// breaks and blank lines. A word longer than a line is cut. No lines for an empty text.
    /// </summary>
    public static List<string> Lines(string text, int width) => Lines(text, width, width);

    /// <summary>The same, with a first line of another width: one that follows a prefix.</summary>
    public static List<string> Lines(string text, int firstWidth, int width)
    {
        var lines = new List<string>();
        if (string.IsNullOrEmpty(text)) return lines;

        int Limit() => Math.Max(1, lines.Count == 0 ? firstWidth : width);

        foreach (var paragraph in text.Split('\n', '\r'))
        {
            if (string.IsNullOrWhiteSpace(paragraph)) { lines.Add(""); continue; }

            string line = "";
            foreach (var next in paragraph.Split(' ', StringSplitOptions.RemoveEmptyEntries))
            {
                if (line.Length > 0 && line.Length + 1 + next.Length <= Limit()) { line += " " + next; continue; }
                if (line.Length > 0) lines.Add(line);
                string word = next;
                while (word.Length > Limit())
                {
                    int cut = Limit();
                    lines.Add(word[..cut]);
                    word = word[cut..];
                }
                line = word;
            }
            if (line.Length > 0) lines.Add(line);
        }
        return lines;
    }

    /// <summary>
    /// <paramref name="text"/> in lines of about <paramref name="width"/>: blank lines are dropped
    /// and a word longer than a line is left whole.
    /// </summary>
    public static IEnumerable<string> Words(string text, int width)
    {
        foreach (var paragraph in text.Split('\n', '\r'))
        {
            string line = "";
            foreach (var word in paragraph.Split(' ', StringSplitOptions.RemoveEmptyEntries))
            {
                if (line.Length > 0 && line.Length + 1 + word.Length > width)
                {
                    yield return line;
                    line = "";
                }
                line = line.Length == 0 ? word : line + " " + word;
            }
            if (line.Length > 0) yield return line;
        }
    }
}
