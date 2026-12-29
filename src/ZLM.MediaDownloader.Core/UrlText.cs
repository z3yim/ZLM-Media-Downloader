using System.Text.RegularExpressions;

namespace ZLM.MediaDownloader.Core;

public static partial class UrlText
{
    [GeneratedRegex(@"https?://[^\s<>""'`]+", RegexOptions.IgnoreCase)]
    private static partial Regex UrlRegex();

    /// <summary>Marks nobody sees that chat apps and right-to-left text leave around a link (zero-width, direction, BOM).</summary>
    private const string Unseen = "\u200B\u200C\u200D\u200E\u200F\u202A\u202B\u202C\u202D\u202E\u2060\u2066\u2067\u2068\u2069\uFEFF";
    private static readonly char[] Around = [.. Unseen, ' ', '\t', '\r', '\n', '\u00A0', '<', '>', '"', '\''];
    private static readonly char[] After = [.. Unseen, '.', ',', ')', ']', ';', '!', '?', '،'];

    /// <summary>
    /// The link when copied text is exactly one link to a supported site (spaces, quotes, &lt; &gt; and invisible marks around it allowed); null for plain text,
    /// several links, other sites or anything too long to be a link.
    /// </summary>
    public static string? Copied(string? text)
    {
        var t = text?.Trim(Around);
        if (string.IsNullOrEmpty(t) || t.Length > 2048 || t.Any(char.IsWhiteSpace)) return null;
        var links = Extract(t);
        return links.Count == 1 && t.StartsWith(links[0], StringComparison.Ordinal) && t.Length - links[0].Length <= 1 ? links[0] : null;
    }

    /// <summary>Engine text for the log: each link cut down to its site.</summary>
    public static string HideLinks(string text) => UrlRegex().Replace(text, m => Uri.TryCreate(m.Value, UriKind.Absolute, out var u) ? $"{u.Scheme}://{u.Host}/…" : "…");

    /// <summary>Every distinct link to a supported platform in a block of text, in order (paste, batch add, the clipboard).</summary>
    public static IReadOnlyList<string> Extract(string? text)
    {
        if (string.IsNullOrWhiteSpace(text)) return [];
        return UrlRegex().Matches(text).Select(m => m.Value.TrimEnd(After))
            .Where(s => Uri.TryCreate(s, UriKind.Absolute, out _) && Platform.Detect(s) != Platform.Other).Distinct(StringComparer.Ordinal).ToList();
    }
}
