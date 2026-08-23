using System.Security.Cryptography;
using System.Text;
using KMLabs.ZakaInsights.DataAccess.Interfaces;

namespace KMLabs.ZakaInsights.DataAccess.Security;

/// <summary>
/// Protects database values with authenticated AES-256-GCM encryption and produces keyed exact-match lookup values.
/// </summary>
public sealed class AesGcmDataEncryptor : IDataEncryptor
{
    private const string Prefix = "zakaenc:v1:";
    private const int KeySize = 32;
    private const int NonceSize = 12;
    private const int TagSize = 16;
    private readonly DataEncryptionOptions _options;
    private readonly IReadOnlyDictionary<string, byte[]> _keys;

    /// <summary>
    /// Initializes a new instance of the <see cref="AesGcmDataEncryptor"/> class.
    /// </summary>
    /// <param name="options">The encryption state, active key identifier, and retained key material.</param>
    /// <exception cref="InvalidOperationException">
    /// A configured key is not a Base64-encoded 256-bit key, or encryption is enabled without a valid active key.
    /// </exception>
    public AesGcmDataEncryptor(DataEncryptionOptions options)
    {
        _options = options;
        _keys = ParseAndValidateKeys(options);
    }

    /// <inheritdoc />
    public string? Protect(string? plaintext, string purpose)
    {
        if (plaintext is null || !_options.Enabled || IsProtected(plaintext))
        {
            return plaintext;
        }

        var key = _keys[_options.ActiveKeyId];
        var nonce = RandomNumberGenerator.GetBytes(NonceSize);
        var plaintextBytes = Encoding.UTF8.GetBytes(plaintext);
        var ciphertext = new byte[plaintextBytes.Length];
        var tag = new byte[TagSize];

        using (var aes = new AesGcm(key, TagSize))
        {
            aes.Encrypt(nonce, plaintextBytes, ciphertext, tag, Encoding.UTF8.GetBytes(purpose));
        }

        var payload = new byte[NonceSize + TagSize + ciphertext.Length];
        nonce.CopyTo(payload, 0);
        tag.CopyTo(payload, NonceSize);
        ciphertext.CopyTo(payload, NonceSize + TagSize);

        return $"{Prefix}{_options.ActiveKeyId}:{Convert.ToBase64String(payload)}";
    }

    /// <inheritdoc />
    public string? Unprotect(string? storedValue, string purpose)
    {
        if (storedValue is null || !IsProtected(storedValue))
        {
            return storedValue;
        }

        var remainder = storedValue[Prefix.Length..];
        var separatorIndex = remainder.IndexOf(':', StringComparison.Ordinal);
        if (separatorIndex <= 0)
        {
            throw new CryptographicException("The encrypted database value has an invalid format.");
        }

        var keyId = remainder[..separatorIndex];
        if (!_keys.TryGetValue(keyId, out var key))
        {
            throw new CryptographicException($"The data encryption key '{keyId}' is not configured.");
        }

        byte[] payload;
        try
        {
            payload = Convert.FromBase64String(remainder[(separatorIndex + 1)..]);
        }
        catch (FormatException exception)
        {
            throw new CryptographicException("The encrypted database value has an invalid payload.", exception);
        }

        if (payload.Length < NonceSize + TagSize)
        {
            throw new CryptographicException("The encrypted database value is truncated.");
        }

        var nonce = payload.AsSpan(0, NonceSize);
        var tag = payload.AsSpan(NonceSize, TagSize);
        var ciphertext = payload.AsSpan(NonceSize + TagSize);
        var plaintext = new byte[ciphertext.Length];

        using (var aes = new AesGcm(key, TagSize))
        {
            aes.Decrypt(nonce, ciphertext, tag, plaintext, Encoding.UTF8.GetBytes(purpose));
        }

        return Encoding.UTF8.GetString(plaintext);
    }

    /// <inheritdoc />
    public string CreateLookup(string normalizedValue, string purpose)
    {
        if (!_options.Enabled)
        {
            return normalizedValue;
        }

        return CreateLookup(normalizedValue, purpose, _options.ActiveKeyId, _keys[_options.ActiveKeyId]);
    }

    /// <inheritdoc />
    public IReadOnlyCollection<string> CreateLookupCandidates(string normalizedValue, string purpose)
    {
        var candidates = new HashSet<string>(StringComparer.Ordinal) { normalizedValue };
        foreach (var pair in _keys)
        {
            candidates.Add(CreateLookup(normalizedValue, purpose, pair.Key, pair.Value));
        }

        return candidates;
    }

    private static bool IsProtected(string value) => value.StartsWith(Prefix, StringComparison.Ordinal);

    private static string CreateLookup(string value, string purpose, string keyId, byte[] key)
    {
        using var hmac = new HMACSHA256(key);
        var digest = hmac.ComputeHash(Encoding.UTF8.GetBytes($"{purpose}\0{value}"));
        return $"zakalookup:v1:{keyId}:{Convert.ToBase64String(digest)}";
    }

    private static IReadOnlyDictionary<string, byte[]> ParseAndValidateKeys(DataEncryptionOptions options)
    {
        var keys = new Dictionary<string, byte[]>(StringComparer.Ordinal);
        foreach (var pair in options.Keys)
        {
            byte[] key;
            try
            {
                key = Convert.FromBase64String(pair.Value);
            }
            catch (FormatException exception)
            {
                throw new InvalidOperationException(
                    $"DataEncryption:Keys:{pair.Key} must be a Base64-encoded 256-bit key.",
                    exception);
            }

            if (key.Length != KeySize)
            {
                throw new InvalidOperationException(
                    $"DataEncryption:Keys:{pair.Key} must decode to exactly {KeySize} bytes.");
            }

            keys.Add(pair.Key, key);
        }

        if (options.Enabled && (string.IsNullOrWhiteSpace(options.ActiveKeyId) || !keys.ContainsKey(options.ActiveKeyId)))
        {
            throw new InvalidOperationException(
                "DataEncryption is enabled but DataEncryption:ActiveKeyId does not identify a configured key.");
        }

        return keys;
    }
}
