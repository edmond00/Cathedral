using System;
using System.Collections.Generic;
using System.Text;

namespace Cathedral.Game.Narrative;

/// <summary>
/// A text the model is writing, cut into the clauses it is shown and said in, as it is written:
/// each clause is put through the words of the world (<see cref="Sanitizer.TextSanitizationPipeline"/>,
/// the mind's own words, the real names) the moment its comma or full stop arrives, and handed on
/// (<see cref="Preview.ILlmPreviewSink.OnClause"/>) to be said while the model writes the next. The
/// text the rewrite returns is these clauses joined, so what is read, what is heard and what is
/// kept on the trees are one text.
///
/// <para><b>Where a clause ends.</b> At a comma, a semicolon, a colon, a dash, a full stop, a
/// question or an exclamation, with any closing quote after it, once a space follows: "3.5",
/// "1,000" and a word broken by a dash do not end one. A clause of fewer than
/// <see cref="MinWords"/> words is joined to the next ("Aye, the barrel is empty." is one): a word
/// or two said alone is said with the fall of an ending and reads as a stammer.</para>
///
/// <para><b>Each clause is processed with all that came before it.</b> The text up to the clause's
/// end is processed whole and the clause is what is new at its end, because a mind's words
/// (<see cref="Sanitizer.PersonaFlavour"/>) decide whether a line is spoken in its register from the
/// line's beginning, and a clause processed alone would decide afresh.</para>
///
/// <para><b>A text cut short</b> (the model stopped at its length, mid-sentence) loses what follows
/// its last clause, and ends on "..." in place of its last mark, as
/// <see cref="TextTruncationUtils.TrimToLastSentence"/> would end it; what was said is kept.</para>
///
/// <para><b>A text that goes wrong partway</b> (<c>refuses</c>: an observation that starts talking to
/// somebody) stops at the last clause before it: the rest is not shown and not said.</para>
/// </summary>
public sealed class NarrationClauses
{
    /// <summary>A clause shorter than this many words is said with the next.</summary>
    public const int MinWords = 3;

    private readonly Func<string, string> _process;
    private readonly Func<string, bool>? _refuses;
    private readonly Action<string>? _emit;
    private readonly StringBuilder _raw = new();
    private readonly StringBuilder _shown = new();
    private int _cut;   // the raw characters already cut into clauses

    /// <param name="process">The raw text up to a clause's end, as it is to be shown.</param>
    /// <param name="refuses">The text shown so far with a new clause: true when it must not be shown.</param>
    /// <param name="emit">Each clause, processed, as it is cut.</param>
    public NarrationClauses(Func<string, string> process, Func<string, bool>? refuses = null, Action<string>? emit = null)
    {
        _process = process;
        _refuses = refuses;
        _emit = emit;
    }

    /// <summary>A clause would have shown what must not be: nothing more is cut.</summary>
    public bool Refused { get; private set; }

    /// <summary>The clauses cut so far, joined.</summary>
    public string Shown => _shown.ToString();

    /// <summary>The raw text fed so far.</summary>
    public string Raw => _raw.ToString();

    /// <summary>More of the text: every clause it completes is cut and handed on.</summary>
    public void Feed(string text)
    {
        if (Refused || string.IsNullOrEmpty(text)) return;
        _raw.Append(text);
        Cut(atEnd: false);
    }

    /// <summary>
    /// The whole raw text, once the model has finished: what the stream did not bring is fed. A
    /// whole that does not continue what was fed is kept to what was fed, which is what was shown.
    /// </summary>
    public void Complete(string whole)
    {
        string fed = _raw.ToString();
        if (whole.Length > fed.Length && whole.StartsWith(fed, StringComparison.Ordinal))
            Feed(whole[fed.Length..]);
        else if (whole != fed && fed.Length == 0)
            Feed(whole);
    }

    /// <summary>
    /// The end of the text: the rest is cut into the last clauses, and the text returned. With
    /// <paramref name="mayBeCutShort"/> (narration, not a spoken line), a rest with no mark at its
    /// end is a text cut short: it is dropped, and the text ends on "...". Null when nothing was
    /// kept — a text refused from its first clause, or no text at all.
    /// </summary>
    public string? Finish(bool mayBeCutShort)
    {
        if (!Refused)
        {
            Cut(atEnd: true);
            string raw = _raw.ToString();
            int last = Math.Max(_cut, LastBoundary(raw, _cut));
            bool cutShort = HasWords(raw, last, raw.Length);
            // A spoken line is kept as it is: what is left is its last clause, the short clauses
            // held back to be said with the next among it.
            if (!mayBeCutShort) { if (HasWords(raw, _cut, raw.Length)) Emit(raw, raw.Length); }
            // Nothing cut yet and no end in sight: the whole, ended as a text cut short is.
            else if (cutShort && _shown.Length == 0 && last == _cut) Emit(raw, raw.Length, s => TextTruncationUtils.TrimToLastSentence(s));
            else
            {
                // The short clauses held back to be said with the next: the next is not coming.
                if (last > _cut) Emit(raw, last);
                if (cutShort && !Refused && _shown.Length > 0) return Close(_shown.ToString(), cutShort: true);
            }
        }
        string shown = _shown.ToString();
        if (!HasWords(shown, 0, shown.Length)) return null;
        return mayBeCutShort ? Close(shown, cutShort: Refused) : shown;
    }

    /// <summary>
    /// <paramref name="text"/> cut into its clauses, whole, by the same rules: each with its start
    /// in the text. For a text that came whole (the playground, a fallback), to be said a clause at a
    /// time all the same.
    /// </summary>
    public static List<(int Start, string Text)> Split(string text)
    {
        var list = new List<(int, string)>();
        int start = 0;
        var cutter = new NarrationClauses(s => s, emit: piece =>
        {
            list.Add((start, piece));
            start += piece.Length;
        });
        cutter.Feed(text);
        cutter.Finish(mayBeCutShort: false);
        return list;
    }

    private void Cut(bool atEnd)
    {
        string raw = _raw.ToString();
        int from = _cut;
        while (!Refused)
        {
            int b = NextBoundary(raw, from, atEnd);
            if (b < 0) return;
            if (Words(raw, _cut, b) < MinWords) { from = b; continue; }
            Emit(raw, b);
            from = _cut;
        }
    }

    private void Emit(string raw, int end, Func<string, string>? last = null)
    {
        string shown = _shown.ToString();
        string upTo = raw[..end];
        string all = _process(last != null ? last(upTo) : upTo);
        string piece = all.StartsWith(shown, StringComparison.Ordinal)
            ? all[shown.Length..]
            : _process(raw[_cut..end]);
        if (_refuses?.Invoke(shown + piece) == true)
        {
            Refused = true;
            return;
        }
        _shown.Append(piece);
        _cut = end;
        if (piece.Length > 0) _emit?.Invoke(piece);
    }

    /// <summary>A text that does not end a sentence ends on "...", its last comma or full stop with it.</summary>
    private static string Close(string text, bool cutShort)
    {
        string t = text.TrimEnd();
        if (!cutShort && EndsSentence(t)) return t;
        t = t.TrimEnd(',', ';', ':', '—', '–', ' ');
        if (t.EndsWith("...", StringComparison.Ordinal) || t.EndsWith('…')) return t;
        return t.EndsWith('.') ? t.TrimEnd('.') + "..." : t + "...";
    }

    private static bool EndsSentence(string t)
    {
        int i = t.Length - 1;
        while (i >= 0 && IsCloser(t[i])) i--;
        return i >= 0 && t[i] is '.' or '!' or '?' or '…';
    }

    private static bool IsMark(char c) => c is ',' or ';' or ':' or '.' or '!' or '?' or '…' or '—' or '–';
    private static bool IsCloser(char c) => c is '"' or '\'' or '”' or '’' or ')' or '»';

    /// <summary>
    /// Where the next clause from <paramref name="from"/> ends: just after a mark (and the marks and
    /// closing quotes after it) that a space follows, or that ends the text once it is whole. -1 when
    /// there is none yet.
    /// </summary>
    private static int NextBoundary(string raw, int from, bool atEnd)
    {
        for (int i = from; i < raw.Length; i++)
        {
            if (!IsMark(raw[i])) continue;
            int j = i;
            while (j + 1 < raw.Length && (raw[j + 1] is '.' or '!' or '?' or '…' || IsCloser(raw[j + 1]))) j++;
            if (j + 1 == raw.Length) return atEnd ? raw.Length : -1;
            if (char.IsWhiteSpace(raw[j + 1])) return j + 1;
            i = j;
        }
        return -1;
    }

    /// <summary>The end of the last clause in <paramref name="raw"/> after <paramref name="from"/>, or -1.</summary>
    private static int LastBoundary(string raw, int from)
    {
        int last = -1, at = from;
        while (true)
        {
            int b = NextBoundary(raw, at, atEnd: true);
            if (b < 0 || b <= at) return last;
            last = b;
            at = b;
            if (b >= raw.Length) return last;
        }
    }

    private static int Words(string s, int from, int to)
    {
        int n = 0;
        bool inWord = false;
        for (int i = from; i < to; i++)
        {
            bool letter = char.IsLetterOrDigit(s[i]);
            if (letter && !inWord) n++;
            inWord = letter;
        }
        return n;
    }

    private static bool HasWords(string s, int from, int to) => Words(s, from, to) > 0;
}
