using System.Security.Cryptography;

namespace VaultTech.Business.Security;

/// <summary>
/// Dosya anahtarlarını ana anahtarla şifreler. Saklama biçimi: Base64(IV + şifreli anahtar + etiket).
/// </summary>
public class MasterKeyProtector : IKeyProtector
{
    // Bilerek sabit: dosya şifreleme stratejisi değişse de eski anahtar kayıtları açılabilmeli.
    private readonly AesEncryptionStrategy _aes = new();
    private readonly byte[] _masterKey;

    /// <param name="masterKeyBase64">Base64 biçiminde 32 baytlık ana anahtar.</param>
    public MasterKeyProtector(string? masterKeyBase64)
    {
        if (string.IsNullOrWhiteSpace(masterKeyBase64))
            throw new InvalidOperationException(
                "Ana anahtar bulunamadı. user-secrets içinde 'Encryption:MasterKey' değerini tanımlayın.");

        // Hata mesajlarına anahtarın kendisi yazılmaz.
        try
        {
            _masterKey = Convert.FromBase64String(masterKeyBase64);
        }
        catch (FormatException)
        {
            throw new InvalidOperationException("Ana anahtar geçerli bir Base64 metni değil.");
        }

        if (_masterKey.Length != _aes.KeySizeBytes)
            throw new InvalidOperationException($"Ana anahtar {_aes.KeySizeBytes} bayt olmalı.");
    }

    public string Protect(byte[] fileKey)
    {
        ArgumentNullException.ThrowIfNull(fileKey);

        var iv = RandomNumberGenerator.GetBytes(_aes.IvSizeBytes);
        var encrypted = _aes.Encrypt(fileKey, _masterKey, iv);
        return Convert.ToBase64String([.. iv, .. encrypted]);
    }

    public byte[] Unprotect(string protectedKey)
    {
        ArgumentException.ThrowIfNullOrEmpty(protectedKey);

        byte[] bytes;
        try
        {
            bytes = Convert.FromBase64String(protectedKey);
        }
        catch (FormatException ex)
        {
            throw new CryptographicException("Anahtar kaydı bozuk.", ex);
        }

        if (bytes.Length < _aes.IvSizeBytes)
            throw new CryptographicException("Anahtar kaydı bozuk.");

        return _aes.Decrypt(bytes[_aes.IvSizeBytes..], _masterKey, bytes[.._aes.IvSizeBytes]);
    }
}
