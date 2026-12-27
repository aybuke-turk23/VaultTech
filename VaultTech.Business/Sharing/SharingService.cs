using VaultTech.Business.Events;
using VaultTech.Business.Permissions;
using VaultTech.DataAccess.Abstractions;
using VaultTech.Entities;

namespace VaultTech.Business.Sharing;

public class SharingService : ISharingService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IPermissionService _permissions;
    private readonly IEventPublisher _events;

    public SharingService(IUnitOfWork unitOfWork, IPermissionService permissions, IEventPublisher events)
    {
        _unitOfWork = unitOfWork;
        _permissions = permissions;
        _events = events;
    }

    public async Task<ShareDetails> GetShareDetailsAsync(int requesterId, ShareTarget target)
    {
        if (!await CanShareAsync(requesterId, target))
            throw new UnauthorizedAccessException("Bu öğenin izinlerini görme yetkiniz yok.");

        var (name, ownerId) = await GetTargetInfoAsync(target);
        var users = await UserNamesAsync();

        var rows = target.Type == ShareTargetType.File
            ? await _unitOfWork.Permissions.FindAsync(p => p.VaultFileId == target.Id)
            : await _unitOfWork.Permissions.FindAsync(p => p.FolderId == target.Id);

        var entries = rows
            .Select(p => new PermissionEntry(p.UserId, users.GetValueOrDefault(p.UserId, "?"), ToActions(p), p.GrantedAt))
            .OrderBy(e => e.UserName)
            .ToList();

        return new ShareDetails(name, users.GetValueOrDefault(ownerId, "?"), entries);
    }

    public async Task GrantAsync(int requesterId, ShareTarget target, string userName, FileAction actions)
    {
        var name = (userName ?? string.Empty).Trim();
        var targetUser = (await _unitOfWork.Users.FindAsync(u => u.UserName == name)).FirstOrDefault()
            ?? throw new InvalidOperationException($"'{name}' adında bir kullanıcı yok.");

        var (_, ownerId) = await GetTargetInfoAsync(target);
        if (targetUser.Id == ownerId)
            throw new InvalidOperationException("Sahibi zaten tüm yetkilere sahip.");

        try
        {
            if (target.Type == ShareTargetType.File)
                await _permissions.GrantFileAccessAsync(requesterId, target.Id, targetUser.Id, actions);
            else
                await _permissions.GrantFolderAccessAsync(requesterId, target.Id, targetUser.Id, actions);
        }
        catch (UnauthorizedAccessException)
        {
            await PublishAsync(VaultEventActions.PermissionGrant, requesterId, target, false, $"Reddedildi: {name} için {actions}");
            throw;
        }

        await PublishAsync(VaultEventActions.PermissionGrant, requesterId, target, true, $"{name}: {actions}");
    }

    public async Task RevokeAsync(int requesterId, ShareTarget target, int targetUserId)
    {
        var targetName = (await _unitOfWork.Users.GetByIdAsync(targetUserId))?.UserName ?? $"#{targetUserId}";

        try
        {
            if (target.Type == ShareTargetType.File)
                await _permissions.RevokeFileAccessAsync(requesterId, target.Id, targetUserId);
            else
                await _permissions.RevokeFolderAccessAsync(requesterId, target.Id, targetUserId);
        }
        catch (UnauthorizedAccessException)
        {
            await PublishAsync(VaultEventActions.PermissionRevoke, requesterId, target, false, $"Reddedildi: {targetName}");
            throw;
        }

        await PublishAsync(VaultEventActions.PermissionRevoke, requesterId, target, true, targetName);
    }

    public async Task<IReadOnlyList<SharedItem>> GetSharedWithMeAsync(int userId)
    {
        var rows = await _unitOfWork.Permissions.FindAsync(p => p.UserId == userId);
        var users = await UserNamesAsync();
        var result = new List<SharedItem>();
        // Rol sınırı (Viewer yalnızca okur) burada da uygulanır; sayfa kullanılabilen izinleri gösterir.
        var limit = await _permissions.GetRoleLimitAsync(userId);

        foreach (var p in rows)
        {
            if (p.VaultFileId is int fileId && await _unitOfWork.VaultFiles.GetByIdAsync(fileId) is { } file
                && file.OwnerId != userId)
            {
                result.Add(new SharedItem(ShareTargetType.File, file.Id, file.FileName,
                    users.GetValueOrDefault(file.OwnerId, "?"), ToActions(p) & limit));
            }
            else if (p.FolderId is int folderId && await _unitOfWork.Folders.GetByIdAsync(folderId) is { } folder
                     && folder.OwnerId != userId)
            {
                result.Add(new SharedItem(ShareTargetType.Folder, folder.Id, folder.Name,
                    users.GetValueOrDefault(folder.OwnerId, "?"), ToActions(p) & limit));
            }
        }

        return result.OrderBy(i => i.Type).ThenBy(i => i.Name).ToList();
    }

    private Task<bool> CanShareAsync(int userId, ShareTarget target) =>
        target.Type == ShareTargetType.File
            ? _permissions.CanAccessFileAsync(userId, target.Id, FileAction.Share)
            : _permissions.CanAccessFolderAsync(userId, target.Id, FileAction.Share);

    private async Task<(string Name, int OwnerId)> GetTargetInfoAsync(ShareTarget target)
    {
        if (target.Type == ShareTargetType.File)
        {
            var file = await _unitOfWork.VaultFiles.GetByIdAsync(target.Id)
                ?? throw new InvalidOperationException("Dosya bulunamadı.");
            return (file.FileName, file.OwnerId);
        }

        var folder = await _unitOfWork.Folders.GetByIdAsync(target.Id)
            ?? throw new InvalidOperationException("Klasör bulunamadı.");
        return (folder.Name, folder.OwnerId);
    }

    private async Task<Dictionary<int, string>> UserNamesAsync() =>
        (await _unitOfWork.Users.GetAllAsync()).ToDictionary(u => u.Id, u => u.UserName);

    private Task PublishAsync(string action, int userId, ShareTarget target, bool success, string details) =>
        _events.PublishAsync(new VaultEvent
        {
            UserId = userId,
            Action = action,
            TargetType = target.Type == ShareTargetType.File ? "File" : "Folder",
            TargetId = target.Id,
            Success = success,
            Details = details
        });

    private static FileAction ToActions(Permission p)
    {
        var a = FileAction.None;
        if (p.CanRead) a |= FileAction.Read;
        if (p.CanWrite) a |= FileAction.Write;
        if (p.CanDelete) a |= FileAction.Delete;
        if (p.CanShare) a |= FileAction.Share;
        return a;
    }
}
