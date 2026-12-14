namespace ZLM.MediaDownloader.Core;

/// <summary>A site the app accepts, by host. ZLM supports these four only (user decision, 2026-12-14); other links are ignored.</summary>
public sealed record Platform(string Id, string Name, string Color, string Glyph, string[] Hosts, string? Note = null)
{
    public static readonly Platform Other = new("other", "Web", "#5B6470", "🌐", []);

    public static readonly IReadOnlyList<Platform> All =
    [
        new("youtube", "YouTube", "#FF0000", "▶", ["youtube.com", "youtu.be", "youtube-nocookie.com"]),
        new("tiktok", "TikTok", "#111111", "♪", ["tiktok.com"], "Photo slideshows are not supported by the engine."),
        new("facebook", "Facebook", "#1877F2", "f", ["facebook.com", "fb.watch", "fb.com"], "Public videos only; Facebook often changes its pages."),
        new("instagram", "Instagram", "#E1306C", "◎", ["instagram.com", "instagr.am"], "Public posts and reels; some need browser cookies."),
    ];

    public static Platform Detect(string? url)
    {
        if (!Uri.TryCreate(url?.Trim(), UriKind.Absolute, out var u)) return Other;
        var host = u.Host.ToLowerInvariant();
        return All.FirstOrDefault(p => p.Hosts.Any(h => host == h || host.EndsWith("." + h, StringComparison.Ordinal))) ?? Other;
    }

    public static Platform ById(string? id) => All.FirstOrDefault(p => p.Id == id) ?? Other;
}
