using System.Text;
using SmartTextExpander.Core.Models;

namespace SmartTextExpander.Core.Matching;

public sealed record MatchResult(Snippet Snippet, int AbbreviationLength);

/// <summary>
/// Pure, UI-free and OS-free matching logic (fully unit-testable).
/// Keeps a rolling buffer of the last typed characters; when a terminator is typed,
/// looks for a registered abbreviation at the end of the buffer.
/// The buffer lives in memory only and is never persisted or logged.
/// </summary>
public sealed class SnippetMatcher
{
    public const int MaxBuffer = 64;
    private readonly StringBuilder _buffer = new();
    private Dictionary<string, Snippet> _index = new(StringComparer.OrdinalIgnoreCase);
    private int _maxLen, _minLen = int.MaxValue;

    public string Buffer => _buffer.ToString();

    public void Rebuild(IEnumerable<Snippet> snippets)
    {
        var d = new Dictionary<string, Snippet>(StringComparer.OrdinalIgnoreCase);
        int max = 0, min = int.MaxValue;
        foreach (var s in snippets)
        {
            if (!s.IsEnabled || !s.AutoExpand || string.IsNullOrEmpty(s.Abbreviation)) continue;
            d[s.Abbreviation] = s;
            max = Math.Max(max, s.Abbreviation.Length);
            min = Math.Min(min, s.Abbreviation.Length);
        }
        _index = d; _maxLen = max; _minLen = min;
    }

    public void Append(char c)
    {
        _buffer.Append(c);
        if (_buffer.Length > MaxBuffer) _buffer.Remove(0, _buffer.Length - MaxBuffer);
    }

    public void Backspace() { if (_buffer.Length > 0) _buffer.Length--; }
    public void Reset() => _buffer.Clear();

    public static bool IsTerminator(char c) => char.IsWhiteSpace(c) || (char.IsPunctuation(c) && c != '_');

    /// <summary>Longest abbreviation ending the buffer that is not part of a larger word.</summary>
    public MatchResult? TryMatch()
    {
        var idx = _index;
        if (idx.Count == 0 || _buffer.Length < _minLen) return null;
        var text = _buffer.ToString();
        for (int len = Math.Min(_maxLen, text.Length); len >= _minLen; len--)
        {
            var start = text.Length - len;
            if (start > 0 && char.IsLetterOrDigit(text[start - 1])) continue;
            if (idx.TryGetValue(text.Substring(start), out var s)) return new MatchResult(s, len);
        }
        return null;
    }
}
