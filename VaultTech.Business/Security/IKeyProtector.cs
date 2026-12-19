namespace VaultTech.Business.Security;

/// <summary>
/// Dosya anahtarlarını veritabanına yazılmadan önce korur.
/// </summary>
public interface IKeyProtector
{
    /// <summary>Dosya anahtarını şifreler. Sonuç KeyRecord.EncryptedKey alanına yazılır.</summary>
    string Protect(byte[] fileKey);

    /// <summary>
    /// Korunmuş anahtarı geri açar. Ana anahtar yanlışsa ya da kayıt bozuksa CryptographicException fırlatır.
    /// </summary>
    byte[] Unprotect(string protectedKey);
}
