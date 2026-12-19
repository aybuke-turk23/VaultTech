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
    /// Klasör yoksa KeyNotFoundException, dosya boşsa ya da MaxFileSizeBytes'tan büyükse ArgumentException fırlatır.
    /// </summary>
    Task<VaultFile> UploadAsync(int userId, int folderId, string fileName, string contentType, byte[] content);

    /// <summary>
    /// Dosyayı çözüp açar ve indirme için döndürür. Dosya yoksa KeyNotFoundException,
    /// şifreli dosya değiştirilmiş ya da anahtar yanlışsa CryptographicException fırlatır.
    /// </summary>
    Task<FileDownload> DownloadAsync(int userId, int fileId);

    /// <summary>Dosyayı, anahtar kaydını ve diskteki şifreli kopyasını siler. Dosya yoksa KeyNotFoundException fırlatır.</summary>
    Task DeleteAsync(int userId, int fileId);

    /// <summary>Klasördeki dosyaları ada göre sıralı döndürür (alt klasörlerdekiler hariç). Klasör yoksa KeyNotFoundException fırlatır.</summary>
    Task<IReadOnlyList<VaultFile>> ListAsync(int userId, int folderId);
}

/// <summary>İndirilen dosya: özgün adı, türü ve çözülmüş içeriği.</summary>
public sealed record FileDownload(string FileName, string ContentType, byte[] Content);

public static class VaultFileLimits
{
    /// <summary>
    /// En büyük dosya boyutu: 20 MB. Blazor'da OpenReadStream(maxAllowedSize: VaultFileLimits.MaxFileSizeBytes)
    /// olarak da verilmeli; yoksa varsayılan 512 KB'ta keser.
    /// </summary>
    public const long MaxFileSizeBytes = 20 * 1024 * 1024;
}
