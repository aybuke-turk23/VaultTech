namespace VaultTech.Business.Services;

public sealed record UserSummary(int Id, string UserName, string RoleName, DateTime CreatedAt);

public enum RoleChangeResult
{
    Changed,
    /// <summary>Rol zaten istenen roldü; bir şey değişmedi.</summary>
    Unchanged,
    /// <summary>İşlemi yapan kullanıcı Admin değil.</summary>
    NotAuthorized,
    /// <summary>
    /// Admin kendi rolünü değiştiremez. Bu kural sistemde her zaman en az bir Admin kalmasını da
    /// garanti eder: rolü düşürülen her Admin'i, Admin olarak kalan başka biri düşürmüş olur.
    /// </summary>
    CannotChangeOwnRole,
    UserNotFound,
    RoleNotFound
}

/// <summary>Admin'in kullanıcıları görmesi ve rollerini değiştirmesi için.</summary>
public interface IUserAdminService
{
    /// <summary>Tüm kullanıcılar. İşlemi yapan Admin değilse UnauthorizedAccessException.</summary>
    Task<IReadOnlyList<UserSummary>> GetUsersAsync(int actingUserId);

    Task<RoleChangeResult> ChangeRoleAsync(int actingUserId, int targetUserId, string roleName);
}
