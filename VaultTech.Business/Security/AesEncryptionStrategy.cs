using System.Security.Cryptography;

namespace VaultTech.Business.Security;

/// <summary>
/// AES-256-GCM ile şifreler. Çıktı biçimi: şifreli veri + 16 baytlık doğrulama etiketi.
/// Etiket, verinin sonradan değiştirilip değiştirilmediğini anlamayı sağlar.
/// </summary>
public class AesEncryptionStrategy : IEncryptionStrategy
{
    private const int TagSize = 16;

    public string AlgorithmName => "AES-256-GCM";
    public int KeySizeBytes => 32;
    public int IvSizeBytes => 12;

    public byte[] Encrypt(byte[] data, byte[] key, byte[] iv)
    {
        ArgumentNullException.ThrowIfNull(data);
        CheckKeyAndIv(key, iv);

        var result = new byte[data.Length + TagSize];
        var cipher = result.AsSpan(0, data.Length);
        var tag = result.AsSpan(data.Length, TagSize);

        using var aes = new AesGcm(key, TagSize);
        aes.Encrypt(iv, data, cipher, tag);
        return result;
    }

    public byte[] Decrypt(byte[] encryptedData, byte[] key, byte[] iv)
    {
        ArgumentNullException.ThrowIfNull(encryptedData);
        CheckKeyAndIv(key, iv);

        if (encryptedData.Length < TagSize)
            throw new CryptographicException("Şifreli veri bozuk: beklenenden kısa.");

        var dataLength = encryptedData.Length - TagSize;
        var cipher = encryptedData.AsSpan(0, dataLength);
        var tag = encryptedData.AsSpan(dataLength, TagSize);
        var result = new byte[dataLength];

        using var aes = new AesGcm(key, TagSize);
        aes.Decrypt(iv, cipher, tag, result);
        return result;
    }

    private void CheckKeyAndIv(byte[] key, byte[] iv)
    {
        ArgumentNullException.ThrowIfNull(key);
        ArgumentNullException.ThrowIfNull(iv);

        if (key.Length != KeySizeBytes)
            throw new ArgumentException($"Anahtar {KeySizeBytes} bayt olmalı.", nameof(key));
        if (iv.Length != IvSizeBytes)
            throw new ArgumentException($"IV {IvSizeBytes} bayt olmalı.", nameof(iv));
    }
}
