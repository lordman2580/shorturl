using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Options;
using ShortUrl.Application.Abstractions.Security;
using ShortUrl.Infrastructure.Options;

namespace ShortUrl.Infrastructure.Security;

/// <summary>
/// AES-GCM symmetric encryption for "enc:" configuration values.
/// Layout: nonce(12) | tag(16) | ciphertext, base64 encoded.
/// Key source: environment variable named in <see cref="SecretsOptions.KeyEnvironmentVariable"/>
/// (base64 32 bytes = 256-bit key).
/// </summary>
public sealed class AesSecretProtector : ISecretProtector
{
    private const int NonceSize = 12;
    private const int TagSize = 16;
    private const int KeySize = 32;

    private readonly byte[] _key;

    public AesSecretProtector(IOptions<SecretsOptions> options)
    {
        var opts = options.Value;
        var envValue = Environment.GetEnvironmentVariable(opts.KeyEnvironmentVariable);

        if (string.IsNullOrEmpty(envValue))
        {
            if (opts.RequireEncryption)
            {
                throw new InvalidOperationException(
                    $"Encryption key environment variable '{opts.KeyEnvironmentVariable}' is not set " +
                    "and Secrets:RequireEncryption is true.");
            }
            _key = new byte[KeySize];
            return;
        }

        var raw = Convert.FromBase64String(envValue);
        if (raw.Length != KeySize)
        {
            throw new InvalidOperationException(
                $"Encryption key must be base64-encoded {KeySize} bytes (256-bit). Got {raw.Length} bytes.");
        }
        _key = raw;
    }

    public string Protect(string plaintext)
    {
        ArgumentNullException.ThrowIfNull(plaintext);
        var plain = Encoding.UTF8.GetBytes(plaintext);
        var nonce = RandomNumberGenerator.GetBytes(NonceSize);
        var cipher = new byte[plain.Length];
        var tag = new byte[TagSize];

        using var aes = new AesGcm(_key, TagSize);
        aes.Encrypt(nonce, plain, cipher, tag);

        var output = new byte[NonceSize + TagSize + cipher.Length];
        Buffer.BlockCopy(nonce, 0, output, 0, NonceSize);
        Buffer.BlockCopy(tag, 0, output, NonceSize, TagSize);
        Buffer.BlockCopy(cipher, 0, output, NonceSize + TagSize, cipher.Length);
        return Convert.ToBase64String(output);
    }

    public string Unprotect(string ciphertext)
    {
        ArgumentNullException.ThrowIfNull(ciphertext);
        var blob = Convert.FromBase64String(ciphertext);
        if (blob.Length < NonceSize + TagSize)
        {
            throw new CryptographicException("Ciphertext blob is too short.");
        }

        var nonce = new byte[NonceSize];
        var tag = new byte[TagSize];
        var cipher = new byte[blob.Length - NonceSize - TagSize];

        Buffer.BlockCopy(blob, 0, nonce, 0, NonceSize);
        Buffer.BlockCopy(blob, NonceSize, tag, 0, TagSize);
        Buffer.BlockCopy(blob, NonceSize + TagSize, cipher, 0, cipher.Length);

        var plain = new byte[cipher.Length];
        using var aes = new AesGcm(_key, TagSize);
        aes.Decrypt(nonce, cipher, tag, plain);
        return Encoding.UTF8.GetString(plain);
    }
}
