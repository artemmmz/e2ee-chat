using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace ChatCore;

public class Cryptography
{
    private const string PackageVersion = "1.0";
    private const string PackageAlgorithm = "RSA-OAEP-SHA256+AES-GCM-256";
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        WriteIndented = false
    };

    public KeyPair GenerateKeyPair(int keySize = 3072)
    {
        if (keySize < 2048) throw new ArgumentOutOfRangeException(nameof(keySize), "Minimum RSA key size is 2048 bits.");
        using var rsa = RSA.Create(keySize);
        var privDer = rsa.ExportPkcs8PrivateKey();
        var pubDer = rsa.ExportSubjectPublicKeyInfo();
        return new KeyPair
        {
            PrivateKeyPem = PemEncode(privDer, "PRIVATE KEY"),
            PublicKeyPem = PemEncode(pubDer, "PUBLIC KEY"),
            KeySize = keySize,
            CreatedAt = DateTime.UtcNow
        };
    }

    public KeyPair ImportKeyPairFromPem(string privateKeyPem)
    {
        if (string.IsNullOrWhiteSpace(privateKeyPem)) throw new ArgumentNullException(nameof(privateKeyPem));
        try
        {
            using var rsa = RSA.Create();
            rsa.ImportFromPem(privateKeyPem.ToCharArray());
            var keySize = rsa.KeySize;
            if (keySize < 2048) throw new CryptographicException("Imported RSA key size is too small.");
            var privDer = rsa.ExportPkcs8PrivateKey();
            var pubDer = rsa.ExportSubjectPublicKeyInfo();
            return new KeyPair
            {
                PrivateKeyPem = PemEncode(privDer, "PRIVATE KEY"),
                PublicKeyPem = PemEncode(pubDer, "PUBLIC KEY"),
                KeySize = keySize,
                CreatedAt = DateTime.UtcNow
            };
        }
        catch (Exception e) when (e is CryptographicException || e is FormatException)
        {
            throw new FormatException("Failed to import private key PEM.", e);
        }
    }

    public static string ExportPrivateKeyPkcs8Pem(RSA rsa)
    {
        if (rsa == null) throw new ArgumentNullException(nameof(rsa));
        var der = rsa.ExportPkcs8PrivateKey();
        return PemEncode(der, "PRIVATE KEY");
    }

    public static string ExportPublicKeySubjectPublicKeyInfoPem(RSA rsa)
    {
        if (rsa == null) throw new ArgumentNullException(nameof(rsa));
        var der = rsa.ExportSubjectPublicKeyInfo();
        return PemEncode(der, "PUBLIC KEY");
    }

    public static string ExportPublicKeyPkcs1Pem(RSA rsa)
    {
        if (rsa == null) throw new ArgumentNullException(nameof(rsa));
        var der = rsa.ExportRSAPublicKey();
        return PemEncode(der, "RSA PUBLIC KEY");
    }

    public EncryptedPackage Encrypt(byte[] plaintext, string recipientPublicKeyPem, bool includeSenderPublicKeyPem = false, string? senderPublicKeyPem = null, object? metadata = null)
    {
        if (plaintext == null) throw new ArgumentNullException(nameof(plaintext));
        if (string.IsNullOrWhiteSpace(recipientPublicKeyPem)) throw new ArgumentNullException(nameof(recipientPublicKeyPem));

        var aesKey = RandomNumberGenerator.GetBytes(32);
        var iv = RandomNumberGenerator.GetBytes(12); // 96-bit nonce for AES-GCM
        byte[] ciphertext;
        byte[] tag = new byte[16];

        try
        {
            using var aes = new AesGcm(aesKey, 16);
            ciphertext = new byte[plaintext.Length];
            aes.Encrypt(iv, plaintext, ciphertext, tag);
        }
        catch (Exception e)
        {
            throw new CryptographicException("AES-GCM encryption failed.", e);
        }

        byte[] encryptedKey;
        try
        {
            using var rsa = RSA.Create();
            rsa.ImportFromPem(recipientPublicKeyPem.ToCharArray());
            encryptedKey = rsa.Encrypt(aesKey, RSAEncryptionPadding.OaepSHA256);
        }
        catch (Exception e) when (e is CryptographicException || e is FormatException)
        {
            throw new FormatException("Failed to import recipient public key PEM or encrypt AES key.", e);
        }

        var pkg = new EncryptedPackage
        {
            Version = PackageVersion,
            Algorithm = PackageAlgorithm,
            EncryptedKey = Convert.ToBase64String(encryptedKey),
            Iv = Convert.ToBase64String(iv),
            Tag = Convert.ToBase64String(tag),
            Ciphertext = Convert.ToBase64String(ciphertext),
            SenderPublicKeyPem = includeSenderPublicKeyPem ? senderPublicKeyPem : null,
            Metadata = metadata
        };

        return pkg;
    }

    public byte[] Decrypt(EncryptedPackage package, string recipientPrivateKeyPem)
    {
        if (package == null) throw new ArgumentNullException(nameof(package));
        if (string.IsNullOrWhiteSpace(recipientPrivateKeyPem)) throw new ArgumentNullException(nameof(recipientPrivateKeyPem));
        if (package.Version != PackageVersion) throw new NotSupportedException($"Unsupported package version: {package.Version}");

        byte[] encryptedKey, iv, tag, ciphertext;
        try
        {
            encryptedKey = Convert.FromBase64String(package.EncryptedKey ?? throw new FormatException("Missing encryptedKey"));
            iv = Convert.FromBase64String(package.Iv ?? throw new FormatException("Missing iv"));
            tag = Convert.FromBase64String(package.Tag ?? throw new FormatException("Missing tag"));
            ciphertext = Convert.FromBase64String(package.Ciphertext ?? throw new FormatException("Missing ciphertext"));
        }
        catch (FormatException e)
        {
            throw new FormatException("EncryptedPackage contains invalid base64 fields.", e);
        }

        byte[] aesKey;
        try
        {
            using var rsa = RSA.Create();
            rsa.ImportFromPem(recipientPrivateKeyPem.ToCharArray());
            aesKey = rsa.Decrypt(encryptedKey, RSAEncryptionPadding.OaepSHA256);
        }
        catch (Exception e) when (e is CryptographicException || e is FormatException)
        {
            throw new CryptographicException("Failed to decrypt AES key with recipient private key.", e);
        }

        try
        {
            using var aes = new AesGcm(aesKey, 16);
            var plaintext = new byte[ciphertext.Length];
            aes.Decrypt(iv, ciphertext, tag, plaintext);
            return plaintext;
        }
        catch (CryptographicException e)
        {
            throw new InvalidDataException("Authentication failed during AES-GCM decryption (tag mismatch or tampered data).", e);
        }
    }

    public string Sign(byte[] data, string privateKeyPem)
    {
        if (data == null) throw new ArgumentNullException(nameof(data));
        if (string.IsNullOrWhiteSpace(privateKeyPem)) throw new ArgumentNullException(nameof(privateKeyPem));
        try
        {
            using var rsa = RSA.Create();
            rsa.ImportFromPem(privateKeyPem.ToCharArray());
            var sig = rsa.SignData(data, HashAlgorithmName.SHA256, RSASignaturePadding.Pss);
            return Convert.ToBase64String(sig);
        }
        catch (Exception e) when (e is CryptographicException || e is FormatException)
        {
            throw new CryptographicException("Signing failed due to invalid private key or crypto error.", e);
        }
    }

    public bool Verify(byte[] data, string signatureBase64, string publicKeyPem)
    {
        if (data == null) throw new ArgumentNullException(nameof(data));
        if (string.IsNullOrWhiteSpace(signatureBase64)) throw new ArgumentNullException(nameof(signatureBase64));
        if (string.IsNullOrWhiteSpace(publicKeyPem)) throw new ArgumentNullException(nameof(publicKeyPem));
        try
        {
            var sig = Convert.FromBase64String(signatureBase64);
            using var rsa = RSA.Create();
            rsa.ImportFromPem(publicKeyPem.ToCharArray());
            return rsa.VerifyData(data, sig, HashAlgorithmName.SHA256, RSASignaturePadding.Pss);
        }
        catch (Exception e) when (e is CryptographicException || e is FormatException)
        {
            return false;
        }
    }

    public EncryptedPackage SignPackage(EncryptedPackage package, string senderPrivateKeyPem)
    {
        if (package == null) throw new ArgumentNullException(nameof(package));
        if (string.IsNullOrWhiteSpace(senderPrivateKeyPem)) throw new ArgumentNullException(nameof(senderPrivateKeyPem));

        var canonical = GetCanonicalPackageBytes(package);
        var signature = Sign(canonical, senderPrivateKeyPem);
        package.Signature = signature;

        try
        {
            using var rsa = RSA.Create();
            rsa.ImportFromPem(senderPrivateKeyPem.ToCharArray());
            var pubPem = ExportPublicKeySubjectPublicKeyInfoPem(rsa);
            package.SenderPublicKeyPem ??= pubPem;
        }
        catch
        {
            // ignore
        }

        return package;
    }

    public bool VerifyPackageSignature(EncryptedPackage package)
    {
        if (package == null) throw new ArgumentNullException(nameof(package));
        if (string.IsNullOrWhiteSpace(package.Signature)) throw new InvalidOperationException("Package does not contain a signature.");
        if (string.IsNullOrWhiteSpace(package.SenderPublicKeyPem)) throw new InvalidOperationException("Package does not contain senderPublicKeyPem.");

        var canonical = GetCanonicalPackageBytes(package);
        return Verify(canonical, package.Signature, package.SenderPublicKeyPem!);
    }

    public static string SerializePackage(EncryptedPackage package)
    {
        if (package == null) throw new ArgumentNullException(nameof(package));
        return JsonSerializer.Serialize(package, JsonOptions);
    }

    public static EncryptedPackage DeserializePackage(string json)
    {
        if (string.IsNullOrWhiteSpace(json)) throw new ArgumentNullException(nameof(json));
        return JsonSerializer.Deserialize<EncryptedPackage>(json, JsonOptions) ?? throw new FormatException("Failed to deserialize package JSON.");
    }

    private static byte[] GetCanonicalPackageBytes(EncryptedPackage package)
    {
        using var ms = new MemoryStream();
        using (var writer = new Utf8JsonWriter(ms, new JsonWriterOptions { Indented = false }))
        {
            writer.WriteStartObject();
            writer.WriteString("version", package.Version);
            writer.WriteString("algorithm", package.Algorithm);
            writer.WriteString("encryptedKey", package.EncryptedKey);
            writer.WriteString("iv", package.Iv);
            writer.WriteString("tag", package.Tag);
            writer.WriteString("ciphertext", package.Ciphertext);
            if (package.Metadata != null)
            {
                writer.WritePropertyName("metadata");
                JsonSerializer.Serialize(writer, package.Metadata, JsonOptions);
            }
            else
            {
                writer.WriteNull("metadata");
            }
            writer.WriteEndObject();
        }
        return ms.ToArray();
    }

    private static string PemEncode(ReadOnlySpan<byte> der, string label)
    {
        const int lineLength = 64;
        var b64 = Convert.ToBase64String(der.ToArray());
        var sb = new StringBuilder();
        sb.AppendLine($"-----BEGIN {label}-----");
        for (int i = 0; i < b64.Length; i += lineLength)
        {
            sb.AppendLine(b64.Substring(i, Math.Min(lineLength, b64.Length - i)));
        }
        sb.AppendLine($"-----END {label}-----");
        return sb.ToString();
    }
}

public class KeyPair
{
    public string PrivateKeyPem { get; set; } = string.Empty;
    public string PublicKeyPem { get; set; } = string.Empty;
    public int KeySize { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class EncryptedPackage
{
    public string Version { get; set; } = string.Empty;
    public string Algorithm { get; set; } = string.Empty;
    public string? EncryptedKey { get; set; }
    public string? Iv { get; set; }
    public string? Tag { get; set; }
    public string? Ciphertext { get; set; }
    public string? SenderPublicKeyPem { get; set; }
    public string? Signature { get; set; }
    public object? Metadata { get; set; }
}