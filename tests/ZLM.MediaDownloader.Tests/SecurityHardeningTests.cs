using System.Text.Json;
using ZLM.MediaDownloader.Core;
using ZLM.MediaDownloader.Engines.YtDlp;

namespace ZLM.MediaDownloader.Tests;

public class SecurityHardeningTests
{
    // Vector produced by ZLM Software Security\tools\zlm-update-sign.ps1 selftest (throwaway key).
    private static readonly Dictionary<string, string> TestKeys = new() { ["t"] = "a3nmvQndXe59p9ynZpNc8p71oNA0PEVpxMw20nmyDaLKTEveAxJSj0AIK1l0aNaWTiYIunGqPPlJz5p1Blww0g==" };
    private const string Sig = "t Xutowic0Lbg0fFd88UFhlsUXMQ3yr8rAKFR1za959Xdg0YunkO1lZGBAOlnBlHGWuM6ooQ4mNGduf/t5ZX8Bmw==";
    private static readonly string Sha = new('a', 64);

    [Fact] public void Valid_publisher_signature_is_accepted() => Assert.True(UpdateSignature.Verify(Sig, "ZLM.Test", "1.0.0", Sha, TestKeys));
    [Fact] public void Signature_for_another_version_is_rejected() => Assert.False(UpdateSignature.Verify(Sig, "ZLM.Test", "1.0.1", Sha, TestKeys));
    [Fact] public void Signature_for_another_app_is_rejected() => Assert.False(UpdateSignature.Verify(Sig, "ZLM.Other", "1.0.0", Sha, TestKeys));
    [Fact] public void Signature_for_another_file_is_rejected() => Assert.False(UpdateSignature.Verify(Sig, "ZLM.Test", "1.0.0", new string('b', 64), TestKeys));
    [Fact] public void Unknown_key_or_garbage_is_rejected()
    {
        Assert.False(UpdateSignature.Verify(Sig.Replace("t ", "x "), "ZLM.Test", "1.0.0", Sha, TestKeys));
        Assert.False(UpdateSignature.Verify("t not-base64!", "ZLM.Test", "1.0.0", Sha, TestKeys));
        Assert.False(UpdateSignature.Verify("", "ZLM.Test", "1.0.0", Sha, TestKeys));
    }
    [Fact] public void Production_keys_reject_the_test_signature() => Assert.False(UpdateSignature.Verify(Sig, "ZLM.Test", "1.0.0", Sha));

    private static JsonElement Release(string url, bool withSig) => JsonDocument.Parse($$"""
        {"tag_name":"v9.0.0","html_url":"x","body":"","assets":[
          {"name":"ZLM-Media-Downloader-9.0.0-setup.exe","browser_download_url":"{{url}}","size":1,"digest":"sha256:{{new string('a', 64)}}"}
          {{(withSig ? $$""",{"name":"s","browser_download_url":"{{url}}.zlmsig","size":1}""" : "")}}]}
        """).RootElement;

    private const string Official = "https://github.com/z3yim/ZLM-Media-Downloader/releases/download/v9.0.0/ZLM-Media-Downloader-9.0.0-setup.exe";

    [Fact] public void Signed_official_release_is_offered() =>
        Assert.Equal(Official + ".zlmsig", new UpdateService(new HttpClient(), "z3yim/ZLM-Media-Downloader").Parse(Release(Official, true), new Version(1, 1, 3))!.SignatureUrl);
    [Fact] public void Release_without_signature_is_not_offered() =>
        Assert.Null(new UpdateService(new HttpClient(), "z3yim/ZLM-Media-Downloader").Parse(Release(Official, false), new Version(1, 1, 3)));
    [Fact] public void Release_hosted_elsewhere_is_not_offered() =>
        Assert.Null(new UpdateService(new HttpClient(), "z3yim/ZLM-Media-Downloader").Parse(Release("https://evil.example/x-setup.exe", true), new Version(1, 1, 3)));
    [Fact] public void Older_release_is_not_offered() =>
        Assert.Null(new UpdateService(new HttpClient(), "z3yim/ZLM-Media-Downloader").Parse(Release(Official, true), new Version(9, 0, 0)));

    [Theory]
    [InlineData("--print title")]
    [InlineData("--netrc")]
    [InlineData("--embed-chapters --no-mtime")]
    public void Ordinary_custom_options_still_pass(string text) => Assert.Null(YtDlpArguments.CheckCustom(text).Refused);
}
