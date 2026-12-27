using VaultTech.Business.Events;
using VaultTech.Business.Permissions;
using VaultTech.Entities;

namespace VaultTech.Business.Files;

/// <summary>
/// Proxy deseni (koruma vekili): gerçek dosya servisiyle aynı arayüzü uygular, kasaya her erişimde
/// önce izni kontrol eder. İzin varsa isteği gerçek servise iletir, yoksa reddeder.
/// Her erişim (başarılı ya da reddedilen) bir olay olarak yayınlanır; denetim kaydı ve
/// güvenlik uyarıları bu olaylardan beslenir.
/// Gerçek servis izinden habersizdir; izin kuralları değişse de ona dokunulmaz.
/// </summary>
public class VaultFileServiceProxy : IVaultFileService
{
    private readonly IVaultFileService _inner;
    private readonly IPermissionService _permissions;
    private readonly IEventPublisher _events;

    public VaultFileServiceProxy(IVaultFileService inner, IPermissionService permissions, IEventPublisher events)
    {
        _inner = inner;
        _permissions = permissions;
        _events = events;
    }

    public async Task<VaultFile> UploadAsync(int userId, int folderId, string fileName, string contentType, byte[] content)
    {
        if (!await _permissions.CanAccessFolderAsync(userId, folderId, FileAction.Write))
            await DenyAsync(VaultEventActions.FileUpload, userId, "Folder", folderId, $"Yetkisiz yükleme denemesi: {fileName}");

        var file = await _inner.UploadAsync(userId, folderId, fileName, contentType, content);
        await PublishAsync(VaultEventActions.FileUpload, userId, "File", file.Id, true, $"{file.FileName} ({file.SizeBytes} bayt)");
        return file;
    }

    public async Task<VaultFile> ReplaceAsync(int userId, int fileId, string contentType, byte[] content)
    {
        if (!await _permissions.CanAccessFileAsync(userId, fileId, FileAction.Write))
            await DenyAsync(VaultEventActions.FileReplace, userId, "File", fileId, "Yetkisiz güncelleme denemesi");

        var file = await _inner.ReplaceAsync(userId, fileId, contentType, content);
        await PublishAsync(VaultEventActions.FileReplace, userId, "File", file.Id, true, $"{file.FileName} ({file.SizeBytes} bayt)");
        return file;
    }

    public async Task<DownloadedFile> DownloadAsync(int userId, int fileId)
    {
        if (!await _permissions.CanAccessFileAsync(userId, fileId, FileAction.Read))
            await DenyAsync(VaultEventActions.FileDownload, userId, "File", fileId, "Yetkisiz indirme denemesi");

        var result = await _inner.DownloadAsync(userId, fileId);
        await PublishAsync(VaultEventActions.FileDownload, userId, "File", fileId, true, result.FileName);
        return result;
    }

    public async Task<VaultFile> DeleteAsync(int userId, int fileId)
    {
        if (!await _permissions.CanAccessFileAsync(userId, fileId, FileAction.Delete))
            await DenyAsync(VaultEventActions.FileDelete, userId, "File", fileId, "Yetkisiz silme denemesi");

        var file = await _inner.DeleteAsync(userId, fileId);
        await PublishAsync(VaultEventActions.FileDelete, userId, "File", fileId, true, file.FileName);
        return file;
    }

    public async Task<IReadOnlyList<VaultFile>> ListAsync(int userId, int folderId)
    {
        // Listeyi gerçek servisten alır, okuma izni olmayan dosyaları ayıklar.
        // (Klasörde okuma izni olan herkes içindeki tüm dosyaları görür; yalnızca tek tek dosya
        // paylaşılmış biri, sadece kendisiyle paylaşılanları görür.)
        var files = await _inner.ListAsync(userId, folderId);
        var visible = new List<VaultFile>(files.Count);
        foreach (var file in files)
        {
            if (await _permissions.CanAccessFileAsync(userId, file.Id, FileAction.Read))
                visible.Add(file);
        }
        return visible;
    }

    private async Task DenyAsync(string action, int userId, string targetType, int targetId, string details)
    {
        await PublishAsync(action, userId, targetType, targetId, false, details);
        throw new UnauthorizedAccessException("Bu işlem için yetkiniz yok.");
    }

    private Task PublishAsync(string action, int userId, string targetType, int targetId, bool success, string? details) =>
        _events.PublishAsync(new VaultEvent
        {
            UserId = userId,
            Action = action,
            TargetType = targetType,
            TargetId = targetId,
            Success = success,
            Details = details
        });
}
