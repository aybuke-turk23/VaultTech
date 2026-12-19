namespace VaultTech.Business.Folders;

/// <summary>
/// Klasör oluşturma, yeniden adlandırma ve silme. Yetki kontrolünü IPermissionService ile
/// kendisi yapar; sayfalar sonucu <see cref="FolderOperationStatus"/> ile gösterir.
/// </summary>
public interface IFolderService
{
    /// <summary>parentFolderId içine yeni klasör oluşturur. Üst klasörde Write yetkisi gerekir.</summary>
    Task<FolderOperationResult> CreateAsync(int actingUserId, int parentFolderId, string name);

    /// <summary>Klasörün adını değiştirir. Klasörde Write yetkisi gerekir. Kök klasörün adı değişmez.</summary>
    Task<FolderOperationResult> RenameAsync(int actingUserId, int folderId, string newName);

    /// <summary>
    /// Boş klasörü siler. Klasörde Delete yetkisi gerekir. Kök klasör silinmez; içinde dosya
    /// veya alt klasör varsa <see cref="FolderOperationStatus.NotEmpty"/> döner.
    /// </summary>
    Task<FolderOperationResult> DeleteAsync(int actingUserId, int folderId);
}
