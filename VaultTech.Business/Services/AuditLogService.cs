using VaultTech.Business.Events;
using VaultTech.DataAccess.Abstractions;

namespace VaultTech.Business.Services;

public class AuditLogService : IAuditLogService
{
    private readonly IUnitOfWork _unitOfWork;

    public AuditLogService(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    public async Task<IReadOnlyList<AuditLogEntry>> GetRecentAsync(int requesterId, int count = 200, bool alertsOnly = false)
    {
        // Sayfadaki [Authorize] yetmez: kural iş katmanında da kontrol edilir (savunma derinliği).
        var requester = await _unitOfWork.Users.GetByIdAsync(requesterId);
        var role = requester is null ? null : await _unitOfWork.Roles.GetByIdAsync(requester.RoleId);
        if (role?.Name != RoleNames.Admin)
            throw new UnauthorizedAccessException("Denetim kaydını yalnızca Admin görebilir.");

        var logs = alertsOnly
            ? await _unitOfWork.AuditLogs.FindAsync(l => l.Action == VaultEventActions.SecurityAlert)
            : await _unitOfWork.AuditLogs.GetAllAsync();

        var userNames = (await _unitOfWork.Users.GetAllAsync()).ToDictionary(u => u.Id, u => u.UserName);

        return logs
            .OrderByDescending(l => l.Timestamp)
            .ThenByDescending(l => l.Id)
            .Take(Math.Max(1, count))
            .Select(l => new AuditLogEntry(
                l.Id,
                l.Timestamp,
                l.UserId is int id && userNames.TryGetValue(id, out var name) ? name : null,
                l.Action,
                l.TargetType,
                l.TargetId,
                l.Success,
                l.Details))
            .ToList();
    }
}
