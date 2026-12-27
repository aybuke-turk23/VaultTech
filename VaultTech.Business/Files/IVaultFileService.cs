using VaultTech.Entities;

namespace VaultTech.Business.Files;

/// <summary>
/// Kasadaki dosyalarla ilgili işler: yükle, indir, sil, listele.
/// Bu servis izin kontrolü yapmaz ve olay yayınlamaz; ikisi de onu saran Proxy'nin işidir.
/// Sayfalar bu servise yalnızca Proxy üzerinden ulaşmalıdır.
/// userId her zaman giriş yapan kullanıcıdan (ISessionService) gelmelidir.
/// </summary>
public interface IVaultFileService
{
    /// <summary>
    /// Dosyayı sıkıştırıp şifreler, diske yazar ve veritabanına kaydeder.
    /// Klasör yoksa, dosya boşsa ya da VaultFileLimits.MaxFileSizeBytes'tan büyükse InvalidOperationException fırlatır.
    /// </summary>
    Task<VaultFile> UploadAsync(int userId, int folderId, string fileName, string contentType, byte[] content);

    /// <summary>
    /// Dosyayı çözüp açar ve indirme için döndürür. Dosya yoksa InvalidOperationException,
    /// şifreli dosya değiştirilmiş ya da anahtar yanlışsa CryptographicException fırlatır.
    /// </summary>
    Task<DownloadedFile> DownloadAsync(int userId, int fileId);

    /// <summary>
    /// Dosyanın içeriğini yenisiyle değiştirir (yeni sürüm). Adı, klasörü ve sahibi aynı kalır, izinler korunur.
    /// Yeni içerik yeni bir anahtarla şifrelenir; eski şifreli kopya diskten silinir.
    /// Dosya yoksa, içerik boşsa ya da VaultFileLimits.MaxFileSizeBytes'tan büyükse InvalidOperationException fırlatır.
    /// </summary>
    Task<VaultFile> ReplaceAsync(int userId, int fileId, string contentType, byte[] content);

    /// <summary>
    /// Dosyayı, anahtar kaydını ve diskteki şifreli kopyasını siler; silinen dosyanın bilgisini döndürür
    /// (denetim kaydına adının yazılabilmesi için). Dosya yoksa InvalidOperationException fırlatır.
    /// </summary>
    Task<VaultFile> DeleteAsync(int userId, int fileId);

    /// <summary>Klasördeki dosyaları ada göre sıralı döndürür (alt klasörlerdekiler hariç). Klasör yoksa InvalidOperationException fırlatır.</summary>
    Task<IReadOnlyList<VaultFile>> ListAsync(int userId, int folderId);
}

/// <summary>İndirilen dosya: özgün adı, türü ve çözülmüş içeriği.</summary>
public sealed record DownloadedFile(string FileName, string ContentType, byte[] Content);
