using VaultTech.DataAccess.Abstractions;
using VaultTech.Entities;

namespace VaultTech.Business.Permissions;

/// <summary>
/// Kurallar:
/// 1. Admin her şeyi yapar.
/// 2. Dosyanın sahibi kendi dosyasında her şeyi yapar.
/// 3. Diğerleri için Permission tablosuna bakılır.
/// Not: Klasör izinlerinin içindeki dosyalara geçip geçmeyeceği (miras) grupça karar verilecek;
/// şimdilik yalnızca dosyaya doğrudan verilen izinler sayılıyor.
/// </summary>
public class PermissionService : IPermissionService
{
    private readonly IUnitOfWork _unitOfWork;

    public PermissionService(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    public async Task<bool> CanAccessFileAsync(int userId, int fileId, FileAction action)
    {
        if (action == FileAction.None)
            return true;

        var user = await _unitOfWork.Users.GetByIdAsync(userId);
        if (user is null)
            return false;

        if (await IsAdminAsync(user))
            return true;

        var file = await _unitOfWork.VaultFiles.GetByIdAsync(fileId);
        if (file is null)
            return false;

        if (file.OwnerId == userId)
            return true;

        var granted = await GetGrantedActionsAsync(userId, fileId);
        return (granted & action) == action;
    }

    public async Task GrantFileAccessAsync(int granterId, int fileId, int targetUserId, FileAction actions)
    {
        if (actions == FileAction.None)
            throw new ArgumentException("En az bir işlem seçilmeli.", nameof(actions));

        await EnsureCanShareAsync(granterId, fileId);

        if (await _unitOfWork.Users.GetByIdAsync(targetUserId) is null)
            throw new InvalidOperationException("İzin verilecek kullanıcı bulunamadı.");

        var existing = await FindFilePermissionAsync(targetUserId, fileId);
        if (existing is null)
        {
            var permission = new Permission { UserId = targetUserId, VaultFileId = fileId };
            Apply(permission, actions);
            await _unitOfWork.Permissions.AddAsync(permission);
        }
        else
        {
            // Var olan izinlerin üstüne eklenir, eski izinler silinmez.
            Apply(existing, actions);
            existing.GrantedAt = DateTime.UtcNow;
            _unitOfWork.Permissions.Update(existing);
        }

        await _unitOfWork.SaveChangesAsync();
    }

    public async Task RevokeFileAccessAsync(int granterId, int fileId, int targetUserId)
    {
        await EnsureCanShareAsync(granterId, fileId);

        var existing = await FindFilePermissionAsync(targetUserId, fileId);
        if (existing is null)
            return;

        _unitOfWork.Permissions.Remove(existing);
        await _unitOfWork.SaveChangesAsync();
    }

    private async Task EnsureCanShareAsync(int userId, int fileId)
    {
        if (!await CanAccessFileAsync(userId, fileId, FileAction.Share))
            throw new UnauthorizedAccessException("Bu dosyanın izinlerini değiştirme yetkiniz yok.");
    }

    private async Task<bool> IsAdminAsync(User user)
    {
        var role = user.Role ?? await _unitOfWork.Roles.GetByIdAsync(user.RoleId);
        return role?.Name == RoleNames.Admin;
    }

    private async Task<FileAction> GetGrantedActionsAsync(int userId, int fileId)
    {
        var permission = await FindFilePermissionAsync(userId, fileId);
        if (permission is null)
            return FileAction.None;

        var actions = FileAction.None;
        if (permission.CanRead) actions |= FileAction.Read;
        if (permission.CanWrite) actions |= FileAction.Write;
        if (permission.CanDelete) actions |= FileAction.Delete;
        if (permission.CanShare) actions |= FileAction.Share;
        return actions;
    }

    private async Task<Permission?> FindFilePermissionAsync(int userId, int fileId)
    {
        var list = await _unitOfWork.Permissions.FindAsync(p => p.UserId == userId && p.VaultFileId == fileId);
        return list.FirstOrDefault();
    }

    private static void Apply(Permission permission, FileAction actions)
    {
        if (actions.HasFlag(FileAction.Read)) permission.CanRead = true;
        if (actions.HasFlag(FileAction.Write)) permission.CanWrite = true;
        if (actions.HasFlag(FileAction.Delete)) permission.CanDelete = true;
        if (actions.HasFlag(FileAction.Share)) permission.CanShare = true;
    }
}
