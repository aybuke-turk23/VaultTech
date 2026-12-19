using VaultTech.Business.Permissions;

namespace VaultTech.Business.Sharing;

/// <summary>
/// Sayfaların paylaşım işleri için kullandığı tek kapı (Facade deseni).
/// İzin kurallarını kendisi bilmez, IPermissionService'e sorar; kullanıcı adını bulma,
/// listeleme ve olay yayınlama gibi işleri bir araya toplar.
/// </summary>
public interface ISharingService
{
    /// <summary>Hedefe doğrudan verilmiş izinler. İsteyenin Share yetkisi yoksa UnauthorizedAccessException.</summary>
    Task<ShareDetails> GetShareDetailsAsync(int requesterId, ShareTarget target);

    /// <summary>Kullanıcı adıyla izin verir. Kullanıcı yoksa ya da hedefin sahibiyse InvalidOperationException.</summary>
    Task GrantAsync(int requesterId, ShareTarget target, string userName, FileAction actions);

    /// <summary>targetUserId'nin hedefe doğrudan verilmiş izinlerini geri alır.</summary>
    Task RevokeAsync(int requesterId, ShareTarget target, int targetUserId);

    /// <summary>Başkalarının bu kullanıcıyla paylaştığı dosya ve klasörler.</summary>
    Task<IReadOnlyList<SharedItem>> GetSharedWithMeAsync(int userId);
}
