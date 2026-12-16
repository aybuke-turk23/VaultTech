namespace VaultTech.Business.Permissions;

/// <summary>
/// Dosya izinlerinin kurallarını bilen servis. Proxy erişime izin verip vermeyeceğine bu servise sorarak karar verir.
/// </summary>
public interface IPermissionService
{
    /// <summary>Kullanıcı, dosya üzerinde istenen işlemlerin hepsini yapabiliyorsa true döner.</summary>
    Task<bool> CanAccessFileAsync(int userId, int fileId, FileAction action);

    /// <summary>
    /// granterId kullanıcısı, targetUserId kullanıcısına dosya üzerinde verilen işlemlerin iznini verir.
    /// Veren kişinin Share yetkisi yoksa UnauthorizedAccessException fırlatır.
    /// </summary>
    Task GrantFileAccessAsync(int granterId, int fileId, int targetUserId, FileAction actions);

    /// <summary>
    /// targetUserId kullanıcısının dosya üzerindeki tüm izinlerini geri alır.
    /// Geri alan kişinin Share yetkisi yoksa UnauthorizedAccessException fırlatır.
    /// </summary>
    Task RevokeFileAccessAsync(int granterId, int fileId, int targetUserId);
}
