using System.Security.Cryptography;
using System.Text;

namespace MaHoa;

internal static class TextCrypto
{
    private const string RsaPrefix = "RSA1:";
    private const string DesPrefix = "DES1:";
    private const string AesPrefix = "AES1:";
    private const int DesIvBytes = 8;
    private const int AesNonceBytes = 12;
    private const int AesTagBytes = 16;
    private const int AesKeyBytes = 32;
    private const int RsaKeyBits = 2048;
    private const int Sha256Bytes = 32;
    private static readonly UTF8Encoding Utf8 = new(false, true);

    public static (string PublicKey, string PrivateKey) GenerateRsa()
    {
        using var rsa = RSA.Create(RsaKeyBits);
        return (rsa.ExportSubjectPublicKeyInfoPem(), rsa.ExportPkcs8PrivateKeyPem());
    }

    public static string GenerateAesKey() => Convert.ToHexString(RandomNumberGenerator.GetBytes(AesKeyBytes));

    public static string GenerateDesKey()
    {
        using var des = DES.Create();
        return Convert.ToHexString(des.Key);
    }

    public static string EncryptRsa(string plaintext, string publicKey)
    {
        using var rsa = RSA.Create();
        ImportRsa(rsa, publicKey, privateKey: false);
        var message = Utf8.GetBytes(plaintext);
        var maxBytes = RsaBlockBytes(rsa) - 2 * Sha256Bytes - 2;
        if (message.Length > maxBytes)
            throw new FormatException($"RSA với khóa này nhận tối đa {maxBytes} byte UTF-8. Đầu vào có {message.Length} byte.");

        var ciphertext = rsa.Encrypt(message, RSAEncryptionPadding.OaepSHA256);
        return RsaPrefix + Convert.ToBase64String(ciphertext);
    }

    public static string DecryptRsa(string ciphertext, string privateKey)
    {
        using var rsa = RSA.Create();
        ImportRsa(rsa, privateKey, privateKey: true);
        var encoded = Decode(ciphertext, RsaPrefix);
        if (encoded.Length != RsaBlockBytes(rsa))
            throw new FormatException("Độ dài bản mã RSA không khớp với kích thước khóa.");

        return Utf8.GetString(rsa.Decrypt(encoded, RSAEncryptionPadding.OaepSHA256));
    }

    public static string EncryptDes(string plaintext, string keyHex)
    {
        using var des = CreateDes(keyHex);
        var iv = RandomNumberGenerator.GetBytes(DesIvBytes);
        var ciphertext = des.EncryptCbc(Utf8.GetBytes(plaintext), iv, PaddingMode.PKCS7);
        return DesPrefix + Convert.ToBase64String([.. iv, .. ciphertext]);
    }

    public static string DecryptDes(string ciphertext, string keyHex)
    {
        using var des = CreateDes(keyHex);
        var data = Decode(ciphertext, DesPrefix);
        if (data.Length <= DesIvBytes || data.Length % DesIvBytes != 0)
            throw new FormatException("Bản mã DES cần chứa IV và ít nhất một khối 8 byte.");

        var plaintext = des.DecryptCbc(data.AsSpan(DesIvBytes), data.AsSpan(0, DesIvBytes), PaddingMode.PKCS7);
        return Utf8.GetString(plaintext);
    }

    public static string EncryptAes(string plaintext, string keyHex)
    {
        using var aes = new AesGcm(ParseKey(keyHex, AesKeyBytes), AesTagBytes);
        var nonce = RandomNumberGenerator.GetBytes(AesNonceBytes);
        var message = Utf8.GetBytes(plaintext);
        var ciphertext = new byte[message.Length];
        var tag = new byte[AesTagBytes];
        aes.Encrypt(nonce, message, ciphertext, tag);
        return AesPrefix + Convert.ToBase64String([.. nonce, .. tag, .. ciphertext]);
    }

    public static string DecryptAes(string ciphertext, string keyHex)
    {
        using var aes = new AesGcm(ParseKey(keyHex, AesKeyBytes), AesTagBytes);
        var data = Decode(ciphertext, AesPrefix);
        const int overhead = AesNonceBytes + AesTagBytes;
        if (data.Length < overhead)
            throw new FormatException("Bản mã AES thiếu nonce hoặc thẻ xác thực.");

        var plaintext = new byte[data.Length - overhead];
        aes.Decrypt(data.AsSpan(0, AesNonceBytes), data.AsSpan(overhead),
            data.AsSpan(AesNonceBytes, AesTagBytes), plaintext);
        return Utf8.GetString(plaintext);
    }

    private static int RsaBlockBytes(RSA rsa) => (rsa.KeySize + 7) / 8;

    private static void ImportRsa(RSA rsa, string text, bool privateKey)
    {
        var description = privateKey ? "riêng" : "công khai";
        var pem = text.AsSpan().Trim();
        if (!PemEncoding.TryFind(pem, out var fields) || fields.Location.GetOffsetAndLength(pem.Length).Length != pem.Length)
            throw new FormatException($"Dán đầy đủ một khóa {description} RSA ở định dạng PEM.");

        var label = pem[fields.Label];
        var valid = privateKey
            ? label.SequenceEqual("PRIVATE KEY") || label.SequenceEqual("RSA PRIVATE KEY")
            : label.SequenceEqual("PUBLIC KEY") || label.SequenceEqual("RSA PUBLIC KEY");
        if (!valid)
            throw new FormatException($"Ô này cần khóa {description} RSA ở định dạng PEM.");

        try
        {
            rsa.ImportFromPem(pem);
        }
        catch (Exception error) when (error is ArgumentException or CryptographicException)
        {
            throw new FormatException($"Khóa {description} RSA không hợp lệ.", error);
        }

        if (rsa.KeySize < RsaKeyBits)
            throw new FormatException($"Khóa RSA cần có ít nhất {RsaKeyBits} bit.");
    }

    private static DES CreateDes(string keyHex)
    {
        var key = ParseKey(keyHex, DesIvBytes);
        if (DES.IsWeakKey(key) || DES.IsSemiWeakKey(key))
            throw new FormatException("Khóa DES yếu hoặc bán yếu. Hãy chọn một khóa khác.");

        var des = DES.Create();
        des.Key = key;
        return des;
    }

    private static byte[] ParseKey(string keyHex, int byteCount)
    {
        var text = keyHex.Trim();
        if (text.Length != 2 * byteCount || text.Any(c => !char.IsAsciiHexDigit(c)))
            throw new FormatException($"Khóa cần đúng {2 * byteCount} ký tự hex (0–9, A–F).");

        return Convert.FromHexString(text);
    }

    private static byte[] Decode(string ciphertext, string prefix)
    {
        var text = ciphertext.Trim();
        if (!text.StartsWith(prefix, StringComparison.Ordinal))
            throw new FormatException($"Bản mã phải bắt đầu bằng {prefix}");

        try
        {
            return Convert.FromBase64String(text[prefix.Length..]);
        }
        catch (FormatException error)
        {
            throw new FormatException("Phần dữ liệu Base64 của bản mã không hợp lệ.", error);
        }
    }
}
