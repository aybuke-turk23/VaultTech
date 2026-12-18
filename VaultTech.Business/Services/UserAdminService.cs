using VaultTech.Business.Events;
using VaultTech.DataAccess.Abstractions;
using VaultTech.Entities;

namespace VaultTech.Business.Services;

/// <summary>
/// Kullanıcı listesi ve rol değiştirme. Sayfa da yalnızca Admin'e açıktır, ama servis
/// her çağrıda işlemi yapanın Admin olduğunu veritabanından ayrıca kontrol eder.
/// </summary>
public class UserAdminService : IUserAdminService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IEventPublisher _events;

    public UserAdminService(IUnitOfWork unitOfWork, IEventPublisher events)
    {
        _unitOfWork = unitOfWork;
        _events = events;
    }

    public async Task<IReadOnlyList<UserSummary>> GetUsersAsync(int actingUserId)
    {
        if (!await IsAdminAsync(actingUserId))
            throw new UnauthorizedAccessException("Kullanıcı listesini yalnızca Admin görebilir.");

        var roles = (await _unitOfWork.Roles.GetAllAsync()).ToDictionary(r => r.Id, r => r.Name);
        var users = await _unitOfWork.Users.GetAllAsync();

        return users
            .OrderBy(u => u.UserName, StringComparer.OrdinalIgnoreCase)
            .Select(u => new UserSummary(u.Id, u.UserName, roles.GetValueOrDefault(u.RoleId, "?"), u.CreatedAt))
            .ToList();
    }

    public async Task<RoleChangeResult> ChangeRoleAsync(int actingUserId, int targetUserId, string roleName)
    {
        if (!await IsAdminAsync(actingUserId))
        {
            await PublishAsync(actingUserId, targetUserId, false, $"Yetkisiz rol değiştirme denemesi: {roleName}");
            return RoleChangeResult.NotAuthorized;
        }

        if (actingUserId == targetUserId)
            return RoleChangeResult.CannotChangeOwnRole;

        var target = await _unitOfWork.Users.GetByIdAsync(targetUserId);
        if (target is null)
            return RoleChangeResult.UserNotFound;

        var newRole = await FindRoleAsync(roleName);
        if (newRole is null)
            return RoleChangeResult.RoleNotFound;

        if (target.RoleId == newRole.Id)
            return RoleChangeResult.Unchanged;

        var oldRoleName = (await _unitOfWork.Roles.GetByIdAsync(target.RoleId))?.Name ?? "?";
        target.RoleId = newRole.Id;
        target.Role = newRole;
        await _unitOfWork.SaveChangesAsync();

        await PublishAsync(actingUserId, targetUserId, true,
            $"{target.UserName}: {oldRoleName} -> {newRole.Name}");
        return RoleChangeResult.Changed;
    }

    private async Task<bool> IsAdminAsync(int userId)
    {
        var user = await _unitOfWork.Users.GetByIdAsync(userId);
        if (user is null)
            return false;

        var role = await _unitOfWork.Roles.GetByIdAsync(user.RoleId);
        return role?.Name == RoleNames.Admin;
    }

    private async Task<Role?> FindRoleAsync(string roleName) =>
        (await _unitOfWork.Roles.FindAsync(r => r.Name == roleName)).FirstOrDefault();

    private Task PublishAsync(int actingUserId, int targetUserId, bool success, string details) =>
        _events.PublishAsync(new VaultEvent
        {
            UserId = actingUserId,
            Action = VaultEventActions.RoleChange,
            TargetType = "User",
            TargetId = targetUserId,
            Success = success,
            Details = details
        });
}
