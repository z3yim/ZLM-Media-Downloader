using System.Security.Cryptography;
using System.Text.Json;

namespace ZLM.MediaDownloader.Core;

public sealed record AppRelease(Version Version, string Tag, string InstallerName, string InstallerUrl, long Size, string Sha256, string Notes, string Page, string SignatureUrl);

/// <summary>Checks GitHub Releases of the app's own repository and downloads an installer verified by SHA-256 and the ZLM publisher signature.</summary>
public sealed class UpdateService(HttpClient http, string repository)
{
    public bool IsConfigured => repository.Contains('/');

    private string DownloadPrefix => $"https://github.com/{repository}/releases/download/";

    public async Task<AppRelease?> CheckAsync(Version current, CancellationToken ct)
    {
        if (!IsConfigured) return null;
        using var req = new HttpRequestMessage(HttpMethod.Get, $"https://api.github.com/repos/{repository}/releases/latest");
        req.Headers.UserAgent.ParseAdd("ZLM-Media-Downloader");
        using var res = await http.SendAsync(req, ct).ConfigureAwait(false);
        if (res.StatusCode == System.Net.HttpStatusCode.NotFound) return null;
        res.EnsureSuccessStatusCode();
        using var doc = JsonDocument.Parse(await res.Content.ReadAsStringAsync(ct).ConfigureAwait(false));
        return Parse(doc.RootElement, current);
    }

    public AppRelease? Parse(JsonElement r, Version current)
    {
        var tag = r.GetProperty("tag_name").GetString() ?? "";
        if (!Version.TryParse(tag.TrimStart('v', 'V'), out var v) || v <= current) return null;
        var assets = r.GetProperty("assets").EnumerateArray().ToList();
        foreach (var a in assets)
        {
            var name = a.GetProperty("name").GetString() ?? "";
            if (!name.EndsWith("-setup.exe", StringComparison.OrdinalIgnoreCase)) continue;
            var url = a.GetProperty("browser_download_url").GetString() ?? "";
            var digest = a.TryGetProperty("digest", out var d) ? d.GetString() : null;
            if (digest?.StartsWith("sha256:", StringComparison.Ordinal) != true) continue; // never offer an unverifiable installer
            if (!url.StartsWith(DownloadPrefix, StringComparison.Ordinal)) continue;
            var sigUrl = assets.Select(s => s.GetProperty("browser_download_url").GetString() ?? "")
                .FirstOrDefault(u => u == url + ".zlmsig");
            if (sigUrl is null) continue; // never offer an update without the publisher signature
            return new AppRelease(v, tag, name, url, a.GetProperty("size").GetInt64(),
                digest[7..], r.TryGetProperty("body", out var b) ? b.GetString() ?? "" : "", r.GetProperty("html_url").GetString() ?? "", sigUrl);
        }
        return null;
    }

    public async Task<string> DownloadAsync(AppRelease rel, string folder, IProgress<double>? progress, CancellationToken ct)
    {
        Directory.CreateDirectory(folder);
        var file = Path.Combine(folder, rel.InstallerName);
        var signature = await http.GetStringAsync(rel.SignatureUrl, ct).ConfigureAwait(false);
        using (var res = await http.GetAsync(rel.InstallerUrl, HttpCompletionOption.ResponseHeadersRead, ct).ConfigureAwait(false))
        {
            res.EnsureSuccessStatusCode();
            await using var src = await res.Content.ReadAsStreamAsync(ct).ConfigureAwait(false);
            await using var dst = File.Create(file);
            var buf = new byte[1 << 16];
            long done = 0;
            int n;
            while ((n = await src.ReadAsync(buf, ct).ConfigureAwait(false)) > 0)
            {
                await dst.WriteAsync(buf.AsMemory(0, n), ct).ConfigureAwait(false);
                progress?.Report(rel.Size > 0 ? (double)(done += n) / rel.Size : 0);
            }
        }
        await using (var s = File.OpenRead(file))
        {
            var hash = Convert.ToHexStringLower(await SHA256.HashDataAsync(s, ct).ConfigureAwait(false));
            if (!hash.Equals(rel.Sha256, StringComparison.OrdinalIgnoreCase)) { s.Close(); File.Delete(file); throw new InvalidDataException("The update failed its SHA-256 check and was deleted."); }
            if (!UpdateSignature.Verify(signature, UpdateSignature.AppId, rel.Version.ToString(), hash))
            { s.Close(); File.Delete(file); throw new InvalidDataException("The update is not signed by ZLM Software and was deleted."); }
        }
        return file;
    }
}
