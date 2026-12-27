using VaultTech.DataAccess.Abstractions;
using VaultTech.Entities;

namespace VaultTech.Business.Permissions;

/// <summary>
/// Kurallar (grupça kararlaştırıldı):
/// 1. Admin her şeyi yapar.
/// 2. Bir dosyanın ya da klasörün sahibi onun üzerinde her şeyi yapar; sahip için izin satırı açılmaz.
/// 3. Klasöre verilen izin (ve klasörün sahipliği), içindeki tüm alt klasörlere ve dosyalara geçer.
/// 4. Diğer durumlarda Permission tablosuna bakılır. Bir kullanıcının izinleri, dosyanın kendisine
///    ve üstündeki tüm klasörlere verilen izinlerin birleşimidir.
/// 5. Rol bu izinlere üst sınır koyar: Viewer, başkalarının dosya ve klasörlerinde yalnızca okuyabilir
///    (kendisine yazma/silme/paylaşma verilmiş olsa bile). Editor için sınır yoktur. Kendi dosyalarında
///    herkes her şeyi yapar. Viewer, Editor yapılınca daha önce verilen izinler hemen geçerli olur.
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

        var (chain, ownsFolder) = await GetFolderChainActionsAsync(userId, file.FolderId);
        if (ownsFolder)
            return true;

        var granted = chain | ToActions(await _unitOfWork.Permissions.FindAsync(
            p => p.UserId == userId && p.VaultFileId == fileId));
        granted &= await RoleLimitAsync(user);
        return (granted & action) == action;
    }

    public async Task<bool> CanAccessFolderAsync(int userId, int folderId, FileAction action)
    {
        if (action == FileAction.None)
            return true;

        var user = await _unitOfWork.Users.GetByIdAsync(userId);
        if (user is null)
            return false;
        if (await IsAdminAsync(user))
            return true;

        if (await _unitOfWork.Folders.GetByIdAsync(folderId) is null)
            return false;

        var (granted, ownsFolder) = await GetFolderChainActionsAsync(userId, folderId);
        if (ownsFolder)
            return true;

        granted &= await RoleLimitAsync(user);
        return (granted & action) == action;
    }

    public async Task<FileAction> GetRoleLimitAsync(int userId)
    {
        var user = await _unitOfWork.Users.GetByIdAsync(userId);
        return user is null ? FileAction.None : await RoleLimitAsync(user);
    }

    private async Task<FileAction> RoleLimitAsync(User user)
    {
        var role = user.Role ?? await _unitOfWork.Roles.GetByIdAsync(user.RoleId);
        return role?.Name == RoleNames.Viewer ? FileAction.Read : FileAction.All;
    }

    public async Task GrantFileAccessAsync(int granterId, int fileId, int targetUserId, FileAction actions)
    {
        if (!await CanAccessFileAsync(granterId, fileId, FileAction.Share))
            throw new UnauthorizedAccessException("Bu dosyanın izinlerini değiştirme yetkiniz yok.");

        var existing = (await _unitOfWork.Permissions.FindAsync(
            p => p.UserId == targetUserId && p.VaultFileId == fileId)).FirstOrDefault();

        await SavePermissionAsync(existing, actions, targetUserId, fileId: fileId, folderId: null);
    }

    public async Task RevokeFileAccessAsync(int granterId, int fileId, int targetUserId)
    {
        if (!await CanAccessFileAsync(granterId, fileId, FileAction.Share))
            throw new UnauthorizedAccessException("Bu dosyanın izinlerini değiştirme yetkiniz yok.");

        await RemoveAsync(await _unitOfWork.Permissions.FindAsync(
            p => p.UserId == targetUserId && p.VaultFileId == fileId));
    }

    public async Task GrantFolderAccessAsync(int granterId, int folderId, int targetUserId, FileAction actions)
    {
        if (!await CanAccessFolderAsync(granterId, folderId, FileAction.Share))
            throw new UnauthorizedAccessException("Bu klasörün izinlerini değiştirme yetkiniz yok.");

        var existing = (await _unitOfWork.Permissions.FindAsync(
            p => p.UserId == targetUserId && p.FolderId == folderId)).FirstOrDefault();

        await SavePermissionAsync(existing, actions, targetUserId, fileId: null, folderId: folderId);
    }

    public async Task RevokeFolderAccessAsync(int granterId, int folderId, int targetUserId)
    {
        if (!await CanAccessFolderAsync(granterId, folderId, FileAction.Share))
            throw new UnauthorizedAccessException("Bu klasörün izinlerini değiştirme yetkiniz yok.");

        await RemoveAsync(await _unitOfWork.Permissions.FindAsync(
            p => p.UserId == targetUserId && p.FolderId == folderId));
    }

    /// <summary>
    /// Klasörden başlayıp köke kadar yukarı çıkar ve yol üzerindeki izinleri birleştirir.
    /// Yoldaki klasörlerden birinin sahibiyse Owns = true döner (sahiplik rol sınırından etkilenmez).
    /// </summary>
    private async Task<(FileAction Actions, bool Owns)> GetFolderChainActionsAsync(int userId, int startFolderId)
    {
        var granted = FileAction.None;
        var visited = new HashSet<int>();
        int? currentId = startFolderId;

        while (currentId is int id && visited.Add(id)) // visited: hatalı veride sonsuz döngüyü önler
        {
            var folder = await _unitOfWork.Folders.GetByIdAsync(id);
            if (folder is null)
                break;
            if (folder.OwnerId == userId)
                return (FileAction.All, true);

            granted |= ToActions(await _unitOfWork.Permissions.FindAsync(
                p => p.UserId == userId && p.FolderId == id));

            // Tüm izinler toplansa bile yukarı çıkmaya devam edilir: üstte bir klasörün sahibiyse
            // rol sınırı uygulanmamalı.
            currentId = folder.ParentId;
        }

        return (granted, false);
    }

    private async Task SavePermissionAsync(Permission? existing, FileAction actions, int targetUserId,
        int? fileId, int? folderId)
    {
        if (actions == FileAction.None)
            throw new ArgumentException("En az bir işlem seçilmeli.", nameof(actions));
        if (await _unitOfWork.Users.GetByIdAsync(targetUserId) is null)
            throw new InvalidOperationException("İzin verilecek kullanıcı bulunamadı.");

        if (existing is null)
        {
            var permission = new Permission { UserId = targetUserId, VaultFileId = fileId, FolderId = folderId };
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

    private async Task RemoveAsync(IReadOnlyList<Permission> permissions)
    {
        if (permissions.Count == 0)
            return;
        foreach (var p in permissions)
            _unitOfWork.Permissions.Remove(p);
        await _unitOfWork.SaveChangesAsync();
    }

    private async Task<bool> IsAdminAsync(User user)
    {
        var role = user.Role ?? await _unitOfWork.Roles.GetByIdAsync(user.RoleId);
        return role?.Name == RoleNames.Admin;
    }

    private static FileAction ToActions(IEnumerable<Permission> permissions)
    {
        var actions = FileAction.None;
        foreach (var p in permissions)
        {
            if (p.CanRead) actions |= FileAction.Read;
            if (p.CanWrite) actions |= FileAction.Write;
            if (p.CanDelete) actions |= FileAction.Delete;
            if (p.CanShare) actions |= FileAction.Share;
        }
        return actions;
    }

    private static void Apply(Permission permission, FileAction actions)
    {
        if (actions.HasFlag(FileAction.Read)) permission.CanRead = true;
        if (actions.HasFlag(FileAction.Write)) permission.CanWrite = true;
        if (actions.HasFlag(FileAction.Delete)) permission.CanDelete = true;
        if (actions.HasFlag(FileAction.Share)) permission.CanShare = true;
    }
}
