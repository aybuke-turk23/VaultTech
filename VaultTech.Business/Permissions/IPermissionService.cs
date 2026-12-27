namespace VaultTech.Business.Permissions;

/// <summary>
/// Dosya ve klasör izinlerinin kurallarını bilen servis.
/// Proxy, bir erişime izin verip vermeyeceğine bu servise sorarak karar verir.
/// </summary>
public interface IPermissionService
{
    /// <summary>Kullanıcı, dosya üzerinde istenen işlemlerin hepsini yapabiliyorsa true döner.</summary>
    Task<bool> CanAccessFileAsync(int userId, int fileId, FileAction action);

    /// <summary>Kullanıcı, klasör üzerinde istenen işlemlerin hepsini yapabiliyorsa true döner.</summary>
    Task<bool> CanAccessFolderAsync(int userId, int folderId, FileAction action);

    /// <summary>
    /// Kullanıcının rolüne göre başkalarının dosya ve klasörlerinde en fazla yapabileceği işlemler:
    /// Viewer için yalnızca Read, diğer roller için All. Kullanıcı yoksa None.
    /// Paylaşılan izinler bu sınırla kesilir; kullanıcının kendi dosyaları bu sınırdan etkilenmez.
    /// </summary>
    Task<FileAction> GetRoleLimitAsync(int userId);

    /// <summary>
    /// granterId, targetUserId'ye dosya üzerinde verilen işlemlerin iznini verir.
    /// Veren kişinin Share yetkisi yoksa UnauthorizedAccessException fırlatır.
    /// </summary>
    Task GrantFileAccessAsync(int granterId, int fileId, int targetUserId, FileAction actions);

    /// <summary>targetUserId'nin dosyaya doğrudan verilmiş izinlerini geri alır.</summary>
    Task RevokeFileAccessAsync(int granterId, int fileId, int targetUserId);

    /// <summary>
    /// granterId, targetUserId'ye klasör üzerinde izin verir. İzin, klasörün içindeki
    /// tüm alt klasörlere ve dosyalara da geçer.
    /// </summary>
    Task GrantFolderAccessAsync(int granterId, int folderId, int targetUserId, FileAction actions);

    /// <summary>targetUserId'nin klasöre doğrudan verilmiş izinlerini geri alır.</summary>
    Task RevokeFolderAccessAsync(int granterId, int folderId, int targetUserId);
}
