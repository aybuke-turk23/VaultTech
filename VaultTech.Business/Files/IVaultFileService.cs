using VaultTech.Entities;

namespace VaultTech.Business.Files;

/// <summary>İndirilen dosya: adı, türü ve çözülmüş içeriği.</summary>
public sealed record DownloadedFile(string FileName, string ContentType, byte[] Content);

/// <summary>
/// Kasadaki dosyalarla çalışan servis (grupça kararlaştırılan ortak arayüz).
/// Gerçek uygulamayı Meral yazar (sıkıştırma + şifreleme, Decorator ile).
/// Sayfalar bu arayüze her zaman <see cref="VaultFileServiceProxy"/> üzerinden ulaşır;
/// izin kontrolü ve olay yayını Proxy'dedir, gerçek serviste değildir.
/// </summary>
public interface IVaultFileService
{
    /// <summary>Dosyayı klasöre yükler. content en fazla 20 MB. Kaydedilen VaultFile döner.</summary>
    Task<VaultFile> UploadAsync(int userId, int folderId, string fileName, string contentType, byte[] content);

    /// <summary>Dosyanın çözülmüş içeriğini döndürür.</summary>
    Task<DownloadedFile> DownloadAsync(int userId, int fileId);

    /// <summary>Dosyayı (diskteki şifreli kopyası ve anahtarıyla) siler.</summary>
    Task DeleteAsync(int userId, int fileId);

    /// <summary>Klasördeki dosyaları döndürür.</summary>
    Task<IReadOnlyList<VaultFile>> ListAsync(int userId, int folderId);
}
