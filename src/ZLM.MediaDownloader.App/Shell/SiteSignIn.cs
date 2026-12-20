using ZLM.MediaDownloader.Core;
using ZLM.MediaDownloader.Localization;

namespace ZLM.MediaDownloader.App;

/// <summary>
/// The user's own sign-in to a site, made in the app's sign-in window and kept in a browser profile of its own, one
/// folder per site. Windows encrypts its cookies for this user (DPAPI); the engine reads them from there, so they are never
/// written out as text, logged or sent anywhere but to the site. Used only after the site asked for a sign-in.
/// No other browser's data is touched.
/// </summary>
public static class SiteSignIn
{
    /// <summary>Where to sign in, and the cookie that shows it worked (only its name is looked at).</summary>
    public static readonly IReadOnlyDictionary<string, (string Page, string Site, string[] Cookies)> Sites = new Dictionary<string, (string, string, string[])>
    {
        ["youtube"] = ("https://accounts.google.com/ServiceLogin?service=youtube&continue=https%3A%2F%2Fwww.youtube.com%2F", "https://www.youtube.com/", ["LOGIN_INFO"]),
        ["tiktok"] = ("https://www.tiktok.com/login", "https://www.tiktok.com/", ["sessionid"]),
        ["facebook"] = ("https://www.facebook.com/login", "https://www.facebook.com/", ["c_user"]),
        ["instagram"] = ("https://www.instagram.com/accounts/login/", "https://www.instagram.com/", ["sessionid"]),
    };

    private static readonly HashSet<string> Asked = []; // sites that asked for a sign-in since the app started

    public static event Action? Changed;

    public static string Folder(string site) => Path.Combine(Services.Paths.Root, "signin", site);
    private static string Marker(string site) => Path.Combine(Folder(site), "signed-in");

    public static bool Has(string site) => Sites.ContainsKey(site) && File.Exists(Marker(site));

    /// <summary>The sign-in for the engine, if the site asked for one; otherwise null: it is read without any account.</summary>
    public static string? CookiesFor(string site) => Asked.Contains(site) && Has(site) ? Source(site) : null;

    /// <summary>The site asks for a sign-in: the stored one, if there is one, from now on.</summary>
    public static string? Ask(string site) { Asked.Add(site); return CookiesFor(site); }

    // yt-dlp's name for this cookie format (Chromium, DPAPI) is "edge"; the path is our own profile, never Edge's
    private static string Source(string site) => "edge:" + Path.Combine(Folder(site), "EBWebView", "Default");

    public static void SignedIn(string site)
    {
        File.WriteAllText(Marker(site), DateTimeOffset.UtcNow.ToString("O"));
        Asked.Add(site);
        Changed?.Invoke();
    }

    /// <summary>Forgets the sign-in: the whole profile folder goes.</summary>
    public static bool SignOut(string site)
    {
        if (!Sites.ContainsKey(site)) return false; // only our own four folders
        Asked.Remove(site);
        try
        {
            if (File.Exists(Marker(site))) File.Delete(Marker(site));
            if (Directory.Exists(Folder(site))) Directory.Delete(Folder(site), true);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { FileLog.Error("Sign out", e); Ui.Error(Loc.T("signin.busy")); return false; }
        finally { Changed?.Invoke(); }
        return true;
    }
}
