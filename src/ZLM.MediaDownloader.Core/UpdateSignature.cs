using System.Security.Cryptography;
using System.Text;

namespace ZLM.MediaDownloader.Core;

/// <summary>
/// Publisher signature for app updates (ZLM Secure Update Standard, profile V1).
/// The private keys never touch GitHub, so a compromised release page cannot forge an update.
/// Signed message: "ZLM-UPDATE-V1|{appId}|{version}|{sha256 lowercase hex}"; signature file: "{keyId} {base64 P1363}".
/// </summary>
public static class UpdateSignature
{
    public const string AppId = "ZLM.MediaDownloader";

    // Current key plus the pre-generated next key, so a key can be rotated or revoked without breaking updates.
    private static readonly Dictionary<string, string> Keys = new(StringComparer.Ordinal)
    {
        ["zlm-update-2026-01"] = "e3PUrAynwTsU4ffAL3sBoVvTvYRRFgzrFsgZSAX/k/KfpdqjpjNBLl0/EiZ43xTg3oLhTAta89A9uDoDRP0dUA==",
        ["zlm-update-2027-01"] = "Nl0O4x5/SdRHPQMEQ9nvvXF26vZXTDREIup3Z0IgLGN39Eq/xR1hQBzVHxzU3Bc66trvyth/kOSgeRexNiRjnw==",
    };

    public static bool Verify(string sigFileText, string appId, string version, string sha256Hex) =>
        Verify(sigFileText, appId, version, sha256Hex, Keys);

    public static bool Verify(string sigFileText, string appId, string version, string sha256Hex, IReadOnlyDictionary<string, string> keys)
    {
        var parts = sigFileText.Trim().Split(' ', 2);
        if (parts.Length != 2 || !keys.TryGetValue(parts[0], out var pub)) return false;
        byte[] sig, xy;
        try { sig = Convert.FromBase64String(parts[1]); xy = Convert.FromBase64String(pub); }
        catch (FormatException) { return false; }
        if (sig.Length != 64 || xy.Length != 64) return false;
        using var ec = ECDsa.Create(new ECParameters { Curve = ECCurve.NamedCurves.nistP256, Q = new ECPoint { X = xy[..32], Y = xy[32..] } });
        var msg = Encoding.UTF8.GetBytes($"ZLM-UPDATE-V1|{appId}|{version}|{sha256Hex.ToLowerInvariant()}");
        return ec.VerifyData(msg, sig, HashAlgorithmName.SHA256);
    }
}
