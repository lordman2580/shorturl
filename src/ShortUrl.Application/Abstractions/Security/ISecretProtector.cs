namespace ShortUrl.Application.Abstractions.Security;

/// <summary>Symmetric encryption for "enc:" configuration values (AES-GCM).</summary>
public interface ISecretProtector
{
    string Protect(string plaintext);
    string Unprotect(string ciphertext);
}
