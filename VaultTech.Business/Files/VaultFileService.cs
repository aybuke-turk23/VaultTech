using System.Security.Cryptography;
using VaultTech.Business.Processing;
using VaultTech.Business.Security;
using VaultTech.DataAccess.Abstractions;
using VaultTech.Entities;

namespace VaultTech.Business.Files;

/// <summary>
/// Yükleme, indirme, silme ve listeleme. İzin kontrolü ve olay yayınlama yapmaz; onları Proxy yapar.
/// </summary>
public class VaultFileService : IVaultFileService
{
    private const string DefaultContentType = "application/octet-stream";

    private readonly IUnitOfWork _unitOfWork;
    private readonly IFileProcessorFactory _processorFactory;
    private readonly IFileStorage _storage;
    private readonly IKeyProtector _keyProtector;
    private readonly IEncryptionStrategy _strategy;

    public VaultFileService(
        IUnitOfWork unitOfWork,
        IFileProcessorFactory processorFactory,
        IFileStorage storage,
        IKeyProtector keyProtector,
        IEncryptionStrategy strategy)
    {
        _unitOfWork = unitOfWork;
        _processorFactory = processorFactory;
        _storage = storage;
        _keyProtector = keyProtector;
        _strategy = strategy;
    }

    public async Task<VaultFile> UploadAsync(int userId, int folderId, string fileName, string contentType, byte[] content)
    {
        ValidateContent(content);

        // "C:\klasör\rapor.pdf" gibi gelen adlardan yalnızca dosya adını al.
        var name = Path.GetFileName((fileName ?? string.Empty).Replace('\\', '/')).Trim();
        if (name.Length == 0)
            throw new InvalidOperationException("Dosya adı boş olamaz.");

        _ = await _unitOfWork.Folders.GetByIdAsync(folderId)
            ?? throw new InvalidOperationException("Klasör bulunamadı.");

        var type = NormalizeType(contentType);
        var (storedName, protectedKey, iv) = await EncryptAndStoreAsync(content, type);

        var file = new VaultFile
        {
            FileName = name,
            StoredPath = storedName,
            ContentType = type,
            SizeBytes = content.Length,
            FolderId = folderId,
            OwnerId = userId,
            UploadedAt = DateTime.UtcNow,
            KeyRecord = new KeyRecord
            {
                Algorithm = _strategy.AlgorithmName,
                EncryptedKey = protectedKey,
                IV = Convert.ToBase64String(iv),
                CreatedAt = DateTime.UtcNow
            }
        };

        try
        {
            await _unitOfWork.VaultFiles.AddAsync(file);
            await _unitOfWork.SaveChangesAsync();
        }
        catch
        {
            // Veritabanına yazılamadıysa diskte sahipsiz şifreli dosya kalmasın.
            await _storage.DeleteAsync(storedName);
            throw;
        }

        return file;
    }

    public async Task<VaultFile> ReplaceAsync(int userId, int fileId, string contentType, byte[] content)
    {
        ValidateContent(content);

        var file = await GetFileAsync(fileId);
        var keyRecord = file.KeyRecord ?? await _unitOfWork.KeyRecords.GetByIdAsync(file.KeyRecordId)
                        ?? throw new CryptographicException("Dosyanın anahtar kaydı bulunamadı.");

        var type = NormalizeType(contentType);
        var oldStoredName = file.StoredPath;
        var (storedName, protectedKey, iv) = await EncryptAndStoreAsync(content, type);

        // Yeni sürüm yeni anahtarla şifrelenir; eski anahtar kaydın üzerine yazılır.
        file.StoredPath = storedName;
        file.ContentType = type;
        file.SizeBytes = content.Length;
        file.UploadedAt = DateTime.UtcNow;
        keyRecord.Algorithm = _strategy.AlgorithmName;
        keyRecord.EncryptedKey = protectedKey;
        keyRecord.IV = Convert.ToBase64String(iv);
        keyRecord.CreatedAt = DateTime.UtcNow;

        try
        {
            _unitOfWork.KeyRecords.Update(keyRecord);
            _unitOfWork.VaultFiles.Update(file);
            await _unitOfWork.SaveChangesAsync();
        }
        catch
        {
            // Kayıt güncellenemediyse eski sürüm geçerli kalır; yeni şifreli kopya diskte sahipsiz kalmasın.
            await _storage.DeleteAsync(storedName);
            throw;
        }

        await _storage.DeleteAsync(oldStoredName);
        return file;
    }

    private static void ValidateContent(byte[] content)
    {
        ArgumentNullException.ThrowIfNull(content);
        if (content.Length == 0)
            throw new InvalidOperationException("Dosya boş.");
        if (content.Length > VaultFileLimits.MaxFileSizeBytes)
            throw new InvalidOperationException("Dosya 20 MB'tan büyük olamaz.");
    }

    private static string NormalizeType(string contentType) =>
        string.IsNullOrWhiteSpace(contentType) ? DefaultContentType : contentType.Trim();

    /// <summary>İçeriği yeni bir anahtarla sıkıştırıp şifreler ve diske yazar. Anahtar bellekte bırakılmaz.</summary>
    private async Task<(string StoredName, string ProtectedKey, byte[] Iv)> EncryptAndStoreAsync(byte[] content, string type)
    {
        var key = RandomNumberGenerator.GetBytes(_strategy.KeySizeBytes);
        var iv = RandomNumberGenerator.GetBytes(_strategy.IvSizeBytes);
        try
        {
            var context = new FileProcessingContext { Key = key, Iv = iv, ContentType = type };
            var processed = _processorFactory.Create().ProcessUpload(content, context);
            var protectedKey = _keyProtector.Protect(key);
            var storedName = await _storage.SaveAsync(processed);
            return (storedName, protectedKey, iv);
        }
        finally
        {
            CryptographicOperations.ZeroMemory(key);
        }
    }

    public async Task<DownloadedFile> DownloadAsync(int userId, int fileId)
    {
        var file = await GetFileAsync(fileId);
        var keyRecord = file.KeyRecord ?? await _unitOfWork.KeyRecords.GetByIdAsync(file.KeyRecordId)
                        ?? throw new CryptographicException("Dosyanın anahtar kaydı bulunamadı.");

        if (keyRecord.Algorithm != _strategy.AlgorithmName)
            throw new NotSupportedException($"Bu dosya '{keyRecord.Algorithm}' ile şifrelenmiş; bu algoritma tanımlı değil.");

        var user = await _unitOfWork.Users.GetByIdAsync(userId);
        var stored = await _storage.ReadAsync(file.StoredPath);
        var key = _keyProtector.Unprotect(keyRecord.EncryptedKey);
        try
        {
            var context = new FileProcessingContext
            {
                Key = key,
                Iv = DecodeIv(keyRecord.IV),
                ContentType = file.ContentType,
                DownloadedBy = user?.UserName
            };
            var content = _processorFactory.Create().ProcessDownload(stored, context);
            return new DownloadedFile(file.FileName, file.ContentType, content);
        }
        finally
        {
            CryptographicOperations.ZeroMemory(key);
        }
    }

    public async Task<VaultFile> DeleteAsync(int userId, int fileId)
    {
        var file = await GetFileAsync(fileId);
        var storedName = file.StoredPath;

        _unitOfWork.VaultFiles.RemoveWithKey(file);
        await _unitOfWork.SaveChangesAsync();

        // Önce kayıt silinir; disk silinemese bile dosya artık açılamaz (anahtarı silindi).
        await _storage.DeleteAsync(storedName);
        return file;
    }

    public async Task<IReadOnlyList<VaultFile>> ListAsync(int userId, int folderId)
    {
        _ = await _unitOfWork.Folders.GetByIdAsync(folderId)
            ?? throw new InvalidOperationException("Klasör bulunamadı.");

        var files = await _unitOfWork.VaultFiles.FindAsync(f => f.FolderId == folderId);
        return files.OrderBy(f => f.FileName, StringComparer.CurrentCultureIgnoreCase).ToList();
    }

    private async Task<VaultFile> GetFileAsync(int fileId) =>
        await _unitOfWork.VaultFiles.GetByIdAsync(fileId)
        ?? throw new InvalidOperationException("Dosya bulunamadı.");

    private static byte[] DecodeIv(string iv)
    {
        try
        {
            return Convert.FromBase64String(iv);
        }
        catch (FormatException ex)
        {
            throw new CryptographicException("Anahtar kaydı bozuk.", ex);
        }
    }
}
