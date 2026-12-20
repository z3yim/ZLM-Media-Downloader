using System.Buffers.Binary;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;

namespace ZLM.MediaDownloader.Engines.Engines;

/// <summary>The makers' own signatures, on top of the published SHA-256: yt-dlp signs its checksum list (OpenPGP), Deno signs its program (Authenticode).</summary>
public static class EngineSignatures
{
    /// <summary>yt-dlp signing key AC0CBBE6848D6A873464AF4E57CF65933B5A7581 (RSA 4096, exponent 65537), from github.com/yt-dlp/yt-dlp/blob/master/public.key.</summary>
    private const string YtDlpModulus = "9Kxfc4xjwLdLYZbeQtXm83HAFV+zW9b/nqkI5PlhGXUxE1QoN1gDOZ4AK5R3Zv32as1IDvqQGKwetBinoO331A3/ktFxShGXXkS2HgGqqioUom1WpQ47zgTs7bt1utOxyxE0AKgO8Ez7iLdlqpqS+tDSHMq9uy8apoHTd5jb2doizvmz9Jykfwvj4BPR+MrcsA2tdszMej5mQp1Tjjrul2RBZnVMcXUPXxQ6nfS3ASmNiwznEmKNbGmNGFomVh7c1aGbtZDs450uRY6v8gRySyJgx+6TcR5u7Pz52rq6ZkBbQxa7pLftpYQ56SlJhq/yP9yB6h/1/vZz6EuLoqkOR6W5QfASvuFn6WohIO+S577jj32SDymMl2v9AO0KIzMIDqw/PKM0/lQpCpJCfoo12e4BzY5nAWlHSiu3wyBDmCOty8nOkFpBkE4oBX30lF1hwwjvWlzYT93o6hVoBjLQlLK25HCZFrlmO6uQEcv9OR20jNyuA1PXqrZ8ZoldVkPJ17iPSYCUEb4eT05J8uS7cas3Jqr1jvU4xwW67NeATxDvX3F8Si/whQW81w0r7wIAK3aqpTKJ3EP8onE5Xy+qsyfBChYqlteEDE3QJ+krrmU6HVwk4iJ8KE+1o47hTyinb3x9Rj+G56nc058y8QkgyBLX8nz7CF/vRiOyZJP82Y0=";

    /// <summary>True when <paramref name="sig"/> is yt-dlp's valid OpenPGP v4 signature of <paramref name="data"/> (binary document, RSA, SHA-256 or SHA-512; RFC 4880 §5.2.3–5.2.4).</summary>
    public static bool YtDlpSigned(byte[] data, byte[] sig)
    {
        using var rsa = RSA.Create(new RSAParameters { Modulus = Convert.FromBase64String(YtDlpModulus), Exponent = [1, 0, 1] });
        return PgpSigned(data, sig, rsa);
    }

    public static bool PgpSigned(byte[] data, byte[] sig, RSA key)
    {
        try
        {
            var s = sig.AsSpan();
            if ((s[0] & 0xC0) != 0x80 || ((s[0] >> 2) & 0xF) != 2) return false; // old-format packet, tag 2: what gpg writes
            s = (s[0] & 3) switch { 0 => s.Slice(2, s[1]), 1 => s.Slice(3, BinaryPrimitives.ReadUInt16BigEndian(s[1..])), _ => default };
            if (s[0] != 4 || s[1] != 0 || s[2] is not (1 or 3)) return false; // v4, binary document, RSA
            var hash = s[3] switch { 8 => HashAlgorithmName.SHA256, 10 => HashAlgorithmName.SHA512, _ => default };
            if (hash == default) return false;
            var hashed = 6 + BinaryPrimitives.ReadUInt16BigEndian(s[4..]);
            var mpi = hashed + 2 + BinaryPrimitives.ReadUInt16BigEndian(s[hashed..]) + 2; // after the unhashed subpackets and the 2 check bytes
            var value = s.Slice(mpi + 2, (BinaryPrimitives.ReadUInt16BigEndian(s[mpi..]) + 7) / 8).ToArray();
            if (value.Length > key.KeySize / 8) return false;
            var padded = new byte[key.KeySize / 8];
            value.CopyTo(padded, padded.Length - value.Length);
            var trailer = new byte[] { 4, 0xFF, 0, 0, 0, 0 };
            BinaryPrimitives.WriteInt32BigEndian(trailer.AsSpan(2), hashed);
            byte[] signed = [.. data, .. s[..hashed], .. trailer];
            return key.VerifyData(signed, padded, hash, RSASignaturePadding.Pkcs1);
        }
        catch (Exception e) when (e is ArgumentOutOfRangeException or IndexOutOfRangeException or CryptographicException) { return false; } // cut short or damaged
    }

    /// <summary>True when Windows trusts the file's Authenticode signature and it was made by <paramref name="publisher"/> (the certificate's organisation).</summary>
    public static bool SignedBy(string file, string publisher)
    {
        var info = new FileInfoW { Size = Marshal.SizeOf<FileInfoW>(), Path = file };
        var p = Marshal.AllocHGlobal(info.Size);
        try
        {
            Marshal.StructureToPtr(info, p, false);
            var data = new TrustData { Size = Marshal.SizeOf<TrustData>(), UiChoice = 2, UnionChoice = 1, File = p, ProvFlags = 0x1000 }; // no window; revocation from the cache only, so it also works offline
            var action = new Guid("00AAC56B-CD44-11d0-8CC2-00C04FC295EE"); // WINTRUST_ACTION_GENERIC_VERIFY_V2
            if (WinVerifyTrust(-1, ref action, ref data) != 0) return false;
#pragma warning disable SYSLIB0057 // the only way to read the signer of a signed program
            using var cert = new X509Certificate2(X509Certificate.CreateFromSignedFile(file));
#pragma warning restore SYSLIB0057
            return cert.SubjectName.EnumerateRelativeDistinguishedNames().Any(n => n.GetSingleElementType().Value == "2.5.4.10" && n.GetSingleElementValue() == publisher);
        }
        catch (CryptographicException) { return false; }
        finally { Marshal.DestroyStructure<FileInfoW>(p); Marshal.FreeHGlobal(p); }
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct FileInfoW { public int Size; [MarshalAs(UnmanagedType.LPWStr)] public string Path; public nint Handle; public nint KnownSubject; }

    [StructLayout(LayoutKind.Sequential)]
    private struct TrustData
    {
        public int Size; public nint PolicyCallback; public nint SipClient; public int UiChoice; public int RevocationChecks; public int UnionChoice;
        public nint File; public int StateAction; public nint StateData; public nint UrlReference; public int ProvFlags; public int UiContext; public nint SignatureSettings;
    }

    [DllImport("wintrust.dll", CharSet = CharSet.Unicode)] private static extern int WinVerifyTrust(nint hwnd, ref Guid action, ref TrustData data);
}
