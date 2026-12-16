namespace VaultTech.Business.Security;

/// <summary>
/// Strategy deseni: değiştirilebilir şifreleme algoritması.
/// Çağıran kod yalnızca bu arayüzü bilir; yeni bir algoritma eklemek için yeni bir sınıf yazmak yeterlidir.
/// </summary>
public interface IEncryptionStrategy
{
    /// <summary>KeyRecord.Algorithm alanına yazılacak ad (ör. "AES-256-GCM").</summary>
    string AlgorithmName { get; }

    /// <summary>Algoritmanın beklediği anahtar uzunluğu (bayt).</summary>
    int KeySizeBytes { get; }

    /// <summary>Algoritmanın beklediği IV uzunluğu (bayt).</summary>
    int IvSizeBytes { get; }

    /// <summary>Veriyi şifreler. Aynı anahtarla aynı IV ikinci kez kullanılmamalıdır.</summary>
    byte[] Encrypt(byte[] data, byte[] key, byte[] iv);

    /// <summary>
    /// Şifreyi çözer. Anahtar yanlışsa ya da veri değiştirilmişse CryptographicException fırlatır.
    /// </summary>
    byte[] Decrypt(byte[] encryptedData, byte[] key, byte[] iv);
}
