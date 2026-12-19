using VaultTech.Business.Events;
using VaultTech.Business.Permissions;
using VaultTech.DataAccess.Abstractions;
using VaultTech.Entities;

namespace VaultTech.Business.Folders;

/// <summary>
/// Klasör yönetimi. Kurallar:
/// - Aynı klasörün içinde aynı adda (büyük/küçük harf farkı gözetmeden) iki klasör olamaz.
/// - Kök klasör (ParentId'si olmayan) silinemez, adı değiştirilemez.
/// - Yalnızca boş klasör silinir; diskteki dosyaları silmek dosya servisinin işidir.
/// - Yeni klasörün sahibi, üst klasörün sahibidir (paylaşılan klasöre eklenen klasör de
///   sahibinin ağacında görünsün diye).
/// Her işlem, başarılı da reddedilen de, denetim kaydına düşer.
/// </summary>
public class FolderService : IFolderService
{
    public const int MaxNameLength = 100;
    private static readonly char[] InvalidNameChars = ['/', '\\', ':', '*', '?', '"', '<', '>', '|'];

    private readonly IUnitOfWork _unitOfWork;
    private readonly IPermissionService _permissions;
    private readonly IEventPublisher _events;

    public FolderService(IUnitOfWork unitOfWork, IPermissionService permissions, IEventPublisher events)
    {
        _unitOfWork = unitOfWork;
        _permissions = permissions;
        _events = events;
    }

    public async Task<FolderOperationResult> CreateAsync(int actingUserId, int parentFolderId, string name)
    {
        var parent = await _unitOfWork.Folders.GetByIdAsync(parentFolderId);
        if (parent is null)
            return FolderOperationResult.Fail(FolderOperationStatus.NotFound);

        if (!await _permissions.CanAccessFolderAsync(actingUserId, parentFolderId, FileAction.Write))
            return await RejectAsync(VaultEventActions.FolderCreate, actingUserId, parentFolderId,
                $"Yetkisiz klasör oluşturma denemesi: {name}");

        var cleanName = NormalizeName(name);
        if (cleanName is null)
            return FolderOperationResult.Fail(FolderOperationStatus.InvalidName);

        if (await NameTakenAsync(parentFolderId, cleanName, exceptFolderId: null))
            return FolderOperationResult.Fail(FolderOperationStatus.NameTaken);

        var folder = new Folder { Name = cleanName, ParentId = parent.Id, OwnerId = parent.OwnerId };
        await _unitOfWork.Folders.AddAsync(folder);
        await _unitOfWork.SaveChangesAsync();

        await PublishAsync(VaultEventActions.FolderCreate, actingUserId, folder.Id, true,
            $"{cleanName} (üst klasör: {parent.Name})");
        return new FolderOperationResult(FolderOperationStatus.Success, folder.Id);
    }

    public async Task<FolderOperationResult> RenameAsync(int actingUserId, int folderId, string newName)
    {
        var folder = await _unitOfWork.Folders.GetByIdAsync(folderId);
        if (folder is null)
            return FolderOperationResult.Fail(FolderOperationStatus.NotFound);

        if (!await _permissions.CanAccessFolderAsync(actingUserId, folderId, FileAction.Write))
            return await RejectAsync(VaultEventActions.FolderRename, actingUserId, folderId,
                $"Yetkisiz yeniden adlandırma denemesi: {folder.Name} -> {newName}");

        if (folder.ParentId is null)
            return FolderOperationResult.Fail(FolderOperationStatus.CannotModifyRoot);

        var cleanName = NormalizeName(newName);
        if (cleanName is null)
            return FolderOperationResult.Fail(FolderOperationStatus.InvalidName);

        if (cleanName == folder.Name)
            return new FolderOperationResult(FolderOperationStatus.Success, folder.Id);

        if (await NameTakenAsync(folder.ParentId.Value, cleanName, exceptFolderId: folder.Id))
            return FolderOperationResult.Fail(FolderOperationStatus.NameTaken);

        var oldName = folder.Name;
        folder.Name = cleanName;
        _unitOfWork.Folders.Update(folder);
        await _unitOfWork.SaveChangesAsync();

        await PublishAsync(VaultEventActions.FolderRename, actingUserId, folder.Id, true, $"{oldName} -> {cleanName}");
        return new FolderOperationResult(FolderOperationStatus.Success, folder.Id);
    }

    public async Task<FolderOperationResult> DeleteAsync(int actingUserId, int folderId)
    {
        var folder = await _unitOfWork.Folders.GetByIdAsync(folderId);
        if (folder is null)
            return FolderOperationResult.Fail(FolderOperationStatus.NotFound);

        if (!await _permissions.CanAccessFolderAsync(actingUserId, folderId, FileAction.Delete))
            return await RejectAsync(VaultEventActions.FolderDelete, actingUserId, folderId,
                $"Yetkisiz klasör silme denemesi: {folder.Name}");

        if (folder.ParentId is null)
            return FolderOperationResult.Fail(FolderOperationStatus.CannotModifyRoot);

        var hasChildren = (await _unitOfWork.Folders.FindAsync(f => f.ParentId == folderId)).Count > 0;
        var hasFiles = (await _unitOfWork.VaultFiles.FindAsync(f => f.FolderId == folderId)).Count > 0;
        if (hasChildren || hasFiles)
            return FolderOperationResult.Fail(FolderOperationStatus.NotEmpty);

        _unitOfWork.Folders.Remove(folder);
        await _unitOfWork.SaveChangesAsync();

        await PublishAsync(VaultEventActions.FolderDelete, actingUserId, folderId, true, folder.Name);
        return new FolderOperationResult(FolderOperationStatus.Success, folderId);
    }

    /// <summary>Baştaki/sondaki boşlukları atar; geçersizse null döner.</summary>
    private static string? NormalizeName(string? name)
    {
        var clean = name?.Trim();
        if (string.IsNullOrEmpty(clean) || clean.Length > MaxNameLength)
            return null;
        if (clean is "." or ".." || clean.IndexOfAny(InvalidNameChars) >= 0 || clean.Any(char.IsControl))
            return null;
        return clean;
    }

    private async Task<bool> NameTakenAsync(int parentFolderId, string name, int? exceptFolderId)
    {
        var siblings = await _unitOfWork.Folders.FindAsync(f => f.ParentId == parentFolderId);
        return siblings.Any(f => f.Id != exceptFolderId
            && string.Equals(f.Name, name, StringComparison.OrdinalIgnoreCase));
    }

    private async Task<FolderOperationResult> RejectAsync(string action, int actingUserId, int folderId, string details)
    {
        await PublishAsync(action, actingUserId, folderId, false, details);
        return FolderOperationResult.Fail(FolderOperationStatus.NotAuthorized);
    }

    private Task PublishAsync(string action, int actingUserId, int folderId, bool success, string details) =>
        _events.PublishAsync(new VaultEvent
        {
            UserId = actingUserId,
            Action = action,
            TargetType = "Folder",
            TargetId = folderId,
            Success = success,
            Details = details
        });
}
